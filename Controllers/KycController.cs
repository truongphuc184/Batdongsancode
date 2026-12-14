using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Batdongsancode.Data;
using Batdongsancode.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Batdongsancode.Controllers;

[ApiController]
[Route("api/[controller]")]
public class KycController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;
    private static readonly ConcurrentDictionary<string, (string Code, DateTime Expiry)> _otpCache = new();

    public KycController(AppDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    private async Task<string?> PersistKycPhotoIfBase64Async(string? raw, int userId, string part)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var trimmed = raw.Trim();
        if (!trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return trimmed;

        var commaIdx = trimmed.IndexOf(',');
        if (commaIdx <= 5) return trimmed;
        var meta = trimmed.Substring(5, commaIdx - 5).ToLowerInvariant();
        var mime = meta.Split(';')[0].Trim();
        var ext = mime switch
        {
            "image/png" => ".png",
            "image/webp" => ".webp",
            "image/gif" => ".gif",
            _ => ".jpg"
        };

        try
        {
            var bytes = Convert.FromBase64String(trimmed.Substring(commaIdx + 1));
            if (bytes.Length == 0 || bytes.Length > 10 * 1024 * 1024) return trimmed;

            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var dir = Path.Combine(webRoot, "uploads", "kyc");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            var fileName = $"kyc_{userId}_{part}_{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(dir, fileName);
            await System.IO.File.WriteAllBytesAsync(fullPath, bytes);
            return $"/uploads/kyc/{fileName}";
        }
        catch
        {
            return trimmed;
        }
    }

    private int? GetCurrentUserId()
    {
        var subClaim = User.FindFirst("sub")?.Value 
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(subClaim, out var id) ? id : null;
    }

    private bool IsAdmin()
    {
        var role = User.FindFirst("role")?.Value 
            ?? User.FindFirst(ClaimTypes.Role)?.Value;
        return role != null && role.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeIdCard(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        return Regex.Replace(raw.Trim(), @"[\s\-\.]", "");
    }

    private static bool IsValidIdCardFormat(string normalized)
    {
        return Regex.IsMatch(normalized, @"^(\d{9}|\d{12})$");
    }

    // 1. GỬI MÃ OTP XÁC THỰC SỐ ĐIỆN THOẠI
    [HttpPost("send-otp")]
    public IActionResult SendOtp([FromBody] SendOtpRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Phone) || req.Phone.Trim().Length < 9)
        {
            return BadRequest(new { message = "Số điện thoại không hợp lệ. Vui lòng nhập số điện thoại Việt Nam gồm 10 chữ số." });
        }

        var phone = req.Phone.Trim();
        // Sinh mã OTP 6 chữ số (mặc định ngẫu nhiên, hoặc 888999 tiện test)
        var random = new Random();
        var otpCode = random.Next(100000, 999999).ToString();

        _otpCache[phone] = (otpCode, DateTime.UtcNow.AddMinutes(10));

        return Ok(new
        {
            success = true,
            phone,
            otp = otpCode, // Trả về OTP trực tiếp trong môi trường đồ án / demo để người dùng & thầy cô kiểm tra dễ dàng
            message = $"Mã OTP xác thực đã được gửi tới số {phone}! (Mã thử nghiệm: {otpCode})"
        });
    }

    // 2. NỘP HỒ SƠ XÁC MINH DANH TÍNH (KYC)
    [HttpPost("submit")]
    [Authorize]
    public async Task<IActionResult> SubmitKyc([FromBody] SubmitKycRequest req)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ" });

        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null) return NotFound(new { message = "Không tìm thấy người dùng" });
        if (!user.IsActive) return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể gửi hồ sơ xác minh." });

        if (user.Role.HasFlag(Role.Admin))
            return StatusCode(403, new { message = "Tài khoản Quản trị viên không thực hiện xác minh danh tính KYC." });

        if (string.IsNullOrWhiteSpace(req.FullName))
            return BadRequest(new { message = "Vui lòng nhập họ và tên thật theo CCCD" });

        if (string.IsNullOrWhiteSpace(req.Phone))
            return BadRequest(new { message = "Vui lòng nhập số điện thoại" });

        var normalizedIdCard = NormalizeIdCard(req.IdCardNumber);
        if (!IsValidIdCardFormat(normalizedIdCard))
            return BadRequest(new { message = "Số CCCD/CMND không hợp lệ (bắt buộc đúng 12 chữ số CCCD hoặc 9 chữ số CMND cũ, chỉ gồm ký tự số)." });

        if (string.IsNullOrWhiteSpace(req.IdCardFront) || string.IsNullOrWhiteSpace(req.IdCardBack))
            return BadRequest(new { message = "Vui lòng tải lên cả 2 mặt trước và sau của CCCD" });

        // QUY ĐỊNH 1 CCCD = 1 TÀI KHOẢN DUY NHẤT:
        // (1) Nếu chính tài khoản này đã xác minh KYC bằng 1 số CCCD khác -> không cho đổi sang CCCD khác
        var ownExistingIdCard = NormalizeIdCard(user.IdCardNumber);
        if (user.IsVerified && !string.IsNullOrEmpty(ownExistingIdCard) && ownExistingIdCard != normalizedIdCard)
        {
            return BadRequest(new
            {
                code = "ID_CARD_LOCKED",
                message = $"Tài khoản của bạn đã được định danh cố định bằng CCCD/CMND {ownExistingIdCard}, không thể đổi sang số CCCD khác!"
            });
        }

        // (2) Lọc trùng CCCD với mọi tài khoản khác đã xác minh hoặc đang chờ duyệt KYC
        var otherUsersWithIdCard = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id != user.Id
                     && u.IdCardNumber != null
                     && (u.IsVerified || u.KycStatus == "Approved" || u.KycStatus == "Pending"))
            .Select(u => new { u.Id, u.Email, u.IdCardNumber })
            .ToListAsync();

        var duplicateUser = otherUsersWithIdCard.FirstOrDefault(u => NormalizeIdCard(u.IdCardNumber) == normalizedIdCard);
        if (duplicateUser != null)
        {
            return Conflict(new
            {
                code = "DUPLICATE_ID_CARD",
                message = $"Số CCCD/CMND '{normalizedIdCard}' đã được sử dụng để xác minh hoặc đang chờ duyệt trên một tài khoản khác. Mỗi số CCCD chỉ được dùng cho duy nhất 1 tài khoản!"
            });
        }

        var otherActiveRequests = await _context.KycRequests
            .AsNoTracking()
            .Where(k => k.UserId != user.Id && (k.Status == "APPROVED" || k.Status == "PENDING"))
            .Select(k => new { k.Id, k.UserId, k.IdCardNumber })
            .ToListAsync();

        if (otherActiveRequests.Any(k => NormalizeIdCard(k.IdCardNumber) == normalizedIdCard))
        {
            return Conflict(new
            {
                code = "DUPLICATE_ID_CARD",
                message = $"Số CCCD/CMND '{normalizedIdCard}' hiện đang nằm trong hồ sơ KYC đã duyệt hoặc chờ duyệt của tài khoản khác. Mỗi số CCCD chỉ được dùng cho duy nhất 1 tài khoản!"
            });
        }

        // Xác thực mã OTP (chấp nhận đúng mã OTP đã gửi qua /send-otp còn hạn, hoặc mã demo cố định 888999/123456)
        var phone = req.Phone.Trim();
        var inputOtp = (req.OtpCode ?? string.Empty).Trim();
        bool isOtpValid = false;
        if (!string.IsNullOrEmpty(inputOtp))
        {
            if (_otpCache.TryGetValue(phone, out var cached) && cached.Expiry > DateTime.UtcNow && cached.Code == inputOtp)
            {
                isOtpValid = true;
                _otpCache.TryRemove(phone, out _);
            }
            else if (inputOtp == "888999" || inputOtp == "123456")
            {
                isOtpValid = true; // Mã thử nghiệm cho môi trường đồ án / demo
            }
        }

        if (!isOtpValid)
        {
            return BadRequest(new { message = "Mã OTP không chính xác hoặc đã hết hạn. Vui lòng bấm 'Gửi mã OTP' để nhận mã mới." });
        }

        // Xác định vai trò đăng ký (lọc chặt chỉ chấp nhận vai trò đăng tin hợp lệ, chặn tự chèn Admin/Agency)
        var rawRequested = new List<string>();
        if (req.RequestedRoles != null) rawRequested.AddRange(req.RequestedRoles);
        if (!string.IsNullOrWhiteSpace(req.RequestedRole)) rawRequested.Add(req.RequestedRole);

        var requestedRolesList = new List<string>();
        foreach (var rawR in rawRequested)
        {
            var tokenRole = (rawR ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(tokenRole) || int.TryParse(tokenRole, out _)) continue;
            if (Enum.TryParse<Role>(tokenRole, true, out var parsed)
                && parsed != Role.None
                && !parsed.HasFlag(Role.Admin)
                && !parsed.HasFlag(Role.Agency))
            {
                var canonical = parsed.ToString();
                if (!requestedRolesList.Contains(canonical, StringComparer.OrdinalIgnoreCase))
                    requestedRolesList.Add(canonical);
            }
        }
        if (requestedRolesList.Count == 0)
        {
            requestedRolesList.Add("Seller");
        }

        var requestedRoleStr = string.Join(",", requestedRolesList);

        // Nếu chính tài khoản này có hồ sơ PENDING cũ chưa duyệt -> đóng hồ sơ cũ để tránh rác
        var oldOwnPending = await _context.KycRequests
            .Where(k => k.UserId == user.Id && k.Status == "PENDING")
            .ToListAsync();
        foreach (var oldReq in oldOwnPending)
        {
            oldReq.Status = "REJECTED";
            oldReq.RejectReason = "Đã thay thế bởi hồ sơ KYC nộp lại mới hơn";
            oldReq.ReviewedAt = DateTime.UtcNow;
        }

        // Lưu ảnh CCCD/CCHN dạng file tĩnh gọn nhẹ (/uploads/kyc/...) thay vì lưu chuỗi base64 hàng MB vào bảng SQL
        var savedFront = await PersistKycPhotoIfBase64Async(req.IdCardFront, user.Id, "front") ?? req.IdCardFront.Trim();
        var savedBack = await PersistKycPhotoIfBase64Async(req.IdCardBack, user.Id, "back") ?? req.IdCardBack.Trim();
        var savedBrokerImg = await PersistKycPhotoIfBase64Async(req.BrokerLicenseImage, user.Id, "broker");

        // Tạo yêu cầu KYC mới
        var kyc = new KycRequest
        {
            UserId = user.Id,
            FullName = req.FullName.Trim(),
            Phone = phone,
            IdCardNumber = normalizedIdCard,
            IdCardFront = savedFront,
            IdCardBack = savedBack,
            TaxCode = string.IsNullOrWhiteSpace(req.TaxCode) ? null : req.TaxCode.Trim(),
            TaxType = string.IsNullOrWhiteSpace(req.TaxType) ? "Cá nhân" : req.TaxType.Trim(),
            RequestedRole = requestedRoleStr,
            BrokerLicenseNumber = string.IsNullOrWhiteSpace(req.BrokerLicenseNumber) ? null : req.BrokerLicenseNumber.Trim(),
            BrokerLicenseImage = savedBrokerImg,
            Status = "PENDING",
            CreatedAt = DateTime.UtcNow
        };

        _context.KycRequests.Add(kyc);

        // Cập nhật trạng thái người dùng
        user.FullName = req.FullName.Trim();
        user.Phone = phone;
        user.PhoneVerified = true;
        user.IdCardNumber = normalizedIdCard;
        user.IdCardFront = savedFront;
        user.IdCardBack = savedBack;
        user.TaxCode = kyc.TaxCode;
        user.TaxType = kyc.TaxType;
        user.BrokerLicenseNumber = kyc.BrokerLicenseNumber;
        user.BrokerLicenseImage = kyc.BrokerLicenseImage;
        user.KycStatus = "Pending";
        user.PendingRoles = requestedRoleStr;
        user.KycRejectReason = null;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                code = "DUPLICATE_ID_CARD",
                message = $"Số CCCD/CMND '{normalizedIdCard}' đã tồn tại trên hệ thống. Mỗi số CCCD chỉ được dùng cho duy nhất 1 tài khoản!"
            });
        }

        return Ok(new
        {
            success = true,
            kycId = kyc.Id,
            status = "PENDING",
            message = "Hồ sơ xác minh danh tính (KYC) đã được gửi thành công! Ban quản trị sẽ kiểm duyệt thông tin và cấp quyền Đăng tin trong thời gian sớm nhất."
        });
    }

    // 3. XEM TRẠNG THÁI KYC CỦA TÔI (Projection gọn nhẹ, không tải chuỗi base64 hàng MB)
    [HttpGet("my-status")]
    [Authorize]
    public async Task<IActionResult> GetMyStatus()
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId.Value)
            .Select(u => new
            {
                u.Id,
                u.IsVerified,
                u.KycStatus,
                u.Phone,
                u.PhoneVerified,
                u.IdCardNumber,
                IdCardFront = u.IdCardFront != null && u.IdCardFront.StartsWith("data:") ? "__BLOB__" : u.IdCardFront,
                IdCardBack = u.IdCardBack != null && u.IdCardBack.StartsWith("data:") ? "__BLOB__" : u.IdCardBack,
                u.TaxCode,
                u.TaxType,
                u.BrokerLicenseNumber,
                u.PendingRoles,
                u.KycRejectReason
            })
            .FirstOrDefaultAsync();
        if (user == null) return NotFound();

        var latestKyc = await _context.KycRequests
            .AsNoTracking()
            .Where(k => k.UserId == user.Id)
            .OrderByDescending(k => k.CreatedAt)
            .Select(k => new { k.Id, k.CreatedAt, k.Status })
            .FirstOrDefaultAsync();

        var frontUrl = user.IdCardFront == "__BLOB__" && latestKyc != null
            ? $"/api/kyc/{latestKyc.Id}/photo/front"
            : (user.IdCardFront == "__BLOB__" ? null : user.IdCardFront);
        var backUrl = user.IdCardBack == "__BLOB__" && latestKyc != null
            ? $"/api/kyc/{latestKyc.Id}/photo/back"
            : (user.IdCardBack == "__BLOB__" ? null : user.IdCardBack);

        return Ok(new
        {
            isVerified = user.IsVerified,
            kycStatus = user.KycStatus,
            phone = user.Phone,
            phoneVerified = user.PhoneVerified,
            idCardNumber = user.IdCardNumber,
            idCardFront = frontUrl,
            idCardBack = backUrl,
            taxCode = user.TaxCode,
            taxType = user.TaxType,
            brokerLicenseNumber = user.BrokerLicenseNumber,
            pendingRoles = user.PendingRoles,
            rejectReason = user.KycRejectReason,
            latestRequestId = latestKyc?.Id,
            submittedAt = latestKyc?.CreatedAt,
            status = latestKyc?.Status ?? user.KycStatus
        });
    }

    private async Task<Dictionary<string, List<(int UserId, string Email)>>> BuildActiveIdCardOwnersMapAsync()
    {
        var activeUsers = await _context.Users
            .AsNoTracking()
            .Where(u => u.IdCardNumber != null && (u.IsVerified || u.KycStatus == "Approved" || u.KycStatus == "Pending"))
            .Select(u => new { u.Id, u.Email, u.IdCardNumber })
            .ToListAsync();

        var map = new Dictionary<string, List<(int UserId, string Email)>>();
        foreach (var u in activeUsers)
        {
            var norm = NormalizeIdCard(u.IdCardNumber);
            if (string.IsNullOrEmpty(norm)) continue;
            if (!map.TryGetValue(norm, out var list))
            {
                list = new List<(int, string)>();
                map[norm] = list;
            }
            if (!list.Any(x => x.UserId == u.Id))
                list.Add((u.Id, u.Email));
        }
        return map;
    }

    private sealed class KycListRow
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? UserEmail { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string IdCardNumber { get; set; } = string.Empty;
        public string? IdCardFront { get; set; }
        public string? IdCardBack { get; set; }
        public string? TaxCode { get; set; }
        public string? TaxType { get; set; }
        public string RequestedRole { get; set; } = string.Empty;
        public string? BrokerLicenseNumber { get; set; }
        public string? BrokerLicenseImage { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? RejectReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public int? ReviewedBy { get; set; }
        public Role? UserRole { get; set; }
        public bool IsVerified { get; set; }
    }

    private IQueryable<KycListRow> ProjectKycList(IQueryable<KycRequest> source)
    {
        // Không tải chuỗi base64 dung lượng lớn (hàng MB) vào JSON danh sách; thay bằng đường dẫn lazy-load /api/kyc/{id}/photo/{part}
        return source.AsNoTracking().Select(k => new KycListRow
        {
            Id = k.Id,
            UserId = k.UserId,
            UserEmail = k.User != null ? k.User.Email : null,
            FullName = k.FullName,
            Phone = k.Phone,
            IdCardNumber = k.IdCardNumber,
            IdCardFront = k.IdCardFront != null && k.IdCardFront.StartsWith("data:") ? "__BLOB__" : k.IdCardFront,
            IdCardBack = k.IdCardBack != null && k.IdCardBack.StartsWith("data:") ? "__BLOB__" : k.IdCardBack,
            TaxCode = k.TaxCode,
            TaxType = k.TaxType,
            RequestedRole = k.RequestedRole,
            BrokerLicenseNumber = k.BrokerLicenseNumber,
            BrokerLicenseImage = k.BrokerLicenseImage != null && k.BrokerLicenseImage.StartsWith("data:") ? "__BLOB__" : k.BrokerLicenseImage,
            Status = k.Status,
            RejectReason = k.RejectReason,
            CreatedAt = k.CreatedAt,
            ReviewedAt = k.ReviewedAt,
            ReviewedBy = k.ReviewedBy,
            UserRole = k.User != null ? k.User.Role : (Role?)null,
            IsVerified = k.User != null && k.User.IsVerified
        });
    }

    // 4. [ADMIN] DANH SÁCH HỒ SƠ KYC CHỜ DUYỆT (PENDING)
    [HttpGet("pending")]
    [Authorize]
    public async Task<IActionResult> GetPendingKyc()
    {
        if (!IsAdmin())
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền xem danh sách duyệt KYC" });

        var pendingList = await ProjectKycList(
                _context.KycRequests
                    .Where(k => k.Status == "PENDING")
                    .OrderByDescending(k => k.CreatedAt))
            .ToListAsync();

        var ownerMap = await BuildActiveIdCardOwnersMapAsync();
        return Ok(pendingList.Select(k => FormatKycRowDto(k, ownerMap)));
    }

    // 5. [ADMIN] TẤT CẢ HỒ SƠ KYC
    [HttpGet("all")]
    [Authorize]
    public async Task<IActionResult> GetAllKyc()
    {
        if (!IsAdmin())
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền xem danh sách duyệt KYC" });

        var allList = await ProjectKycList(
                _context.KycRequests
                    .OrderByDescending(k => k.CreatedAt))
            .ToListAsync();

        var ownerMap = await BuildActiveIdCardOwnersMapAsync();
        return Ok(allList.Select(k => FormatKycRowDto(k, ownerMap)));
    }

    // 5.1 [ADMIN / CHỦ HỒ SƠ] TẢI RIÊNG ẢNH GIẤY TỜ KYC DẠNG NHỊ PHÂN (TRÁNH PHÌNH JSON DANH SÁCH)
    [HttpGet("{id}/photo/{part}")]
    [Authorize]
    public async Task<IActionResult> GetKycPhoto(int id, string part)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var partKey = (part ?? string.Empty).Trim().ToLowerInvariant();
        if (partKey != "front" && partKey != "back" && partKey != "broker")
            return BadRequest(new { message = "Loại ảnh giấy tờ không hợp lệ" });

        var row = await _context.KycRequests
            .AsNoTracking()
            .Where(k => k.Id == id)
            .Select(k => new
            {
                k.UserId,
                Photo = partKey == "front" ? k.IdCardFront
                    : partKey == "back" ? k.IdCardBack
                    : k.BrokerLicenseImage
            })
            .FirstOrDefaultAsync();

        if (row == null || string.IsNullOrWhiteSpace(row.Photo))
            return NotFound();

        if (!IsAdmin() && row.UserId != userId.Value)
            return StatusCode(403, new { message = "Bạn không có quyền xem ảnh giấy tờ KYC này" });

        var raw = row.Photo.Trim();
        if (raw.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            var commaIdx = raw.IndexOf(',');
            if (commaIdx <= 5) return NotFound();
            var meta = raw.Substring(5, commaIdx - 5);
            var mime = meta.Split(';')[0].Trim();
            if (string.IsNullOrWhiteSpace(mime) || !mime.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                mime = "image/jpeg";
            try
            {
                var bytes = Convert.FromBase64String(raw.Substring(commaIdx + 1));
                Response.Headers.CacheControl = "private, max-age=3600";
                return File(bytes, mime);
            }
            catch
            {
                return NotFound();
            }
        }

        return Redirect(raw);
    }

    // 6. [ADMIN] PHÊ DUYỆT HỒ SƠ KYC (APPROVE)
    [HttpPut("{id}/approve")]
    [Authorize]
    public async Task<IActionResult> ApproveKyc(int id)
    {
        if (!IsAdmin())
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền duyệt KYC" });

        var kyc = await _context.KycRequests.Include(k => k.User).FirstOrDefaultAsync(k => k.Id == id);
        if (kyc == null) return NotFound(new { message = "Không tìm thấy hồ sơ KYC" });
        if (!string.Equals(kyc.Status, "PENDING", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = $"Hồ sơ KYC này đã được xử lý trước đó (Trạng thái: {kyc.Status})." });

        // KIỂM TRA TRÙNG CCCD LẦN 2 TRƯỚC KHI DUYỆT (Chặn trường hợp 2 tài khoản dùng chung 1 CCCD)
        var normIdCard = NormalizeIdCard(kyc.IdCardNumber);
        if (!IsValidIdCardFormat(normIdCard))
            return BadRequest(new { message = "Số CCCD/CMND trong hồ sơ không đúng định dạng 9 hoặc 12 chữ số!" });

        var otherVerifiedUsers = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id != kyc.UserId && u.IdCardNumber != null && (u.IsVerified || u.KycStatus == "Approved"))
            .Select(u => new { u.Id, u.Email, u.IdCardNumber })
            .ToListAsync();

        var conflictOwner = otherVerifiedUsers.FirstOrDefault(u => NormalizeIdCard(u.IdCardNumber) == normIdCard);
        if (conflictOwner != null)
        {
            return Conflict(new
            {
                code = "DUPLICATE_ID_CARD",
                message = $"Không thể phê duyệt! Số CCCD '{normIdCard}' đã được dùng để xác minh cho tài khoản '{conflictOwner.Email}' (ID #{conflictOwner.Id}). Vui lòng từ chối hồ sơ trùng lặp này!"
            });
        }

        var adminUserId = GetCurrentUserId();

        kyc.IdCardNumber = normIdCard;
        kyc.Status = "APPROVED";
        kyc.ReviewedAt = DateTime.UtcNow;
        kyc.ReviewedBy = adminUserId;
        kyc.RejectReason = null;

        var user = kyc.User;
        if (user != null)
        {
            user.IsVerified = true;
            user.KycStatus = "Approved";
            user.KycRejectReason = null;
            user.IdCardNumber = normIdCard;

            // Kích hoạt vai trò đã yêu cầu: Thêm quyền Seller, Landlord hoặc Agent vào user.Role
            var rolesToActivate = kyc.RequestedRole.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            Role newRole = user.Role;
            foreach (var r in rolesToActivate)
            {
                if (!int.TryParse(r, out _) && Enum.TryParse<Role>(r, true, out var parsedRole) && !parsedRole.HasFlag(Role.Admin) && !parsedRole.HasFlag(Role.Agency))
                {
                    newRole |= parsedRole;
                }
            }

            if (newRole != Role.None)
            {
                user.Role = newRole;
            }

            // Đồng bộ tạm ẩn / khôi phục tin đăng nếu vai trò thay đổi sau khi duyệt KYC
            await AuthController.SyncUserListingsByRoleAsync(_context, user.Id, user.Role, DateTime.UtcNow);

            // Chỉ cấp 5 lượt đẩy khởi tạo DUY NHẤT 1 lần khi duyệt KYC lần đầu (chống cày lượt)
            if (!user.HasReceivedStarterPushes)
            {
                if (user.RemainingPushes < 5)
                {
                    user.RemainingPushes = 5;
                }
                user.HasReceivedStarterPushes = true;
            }

            user.PendingRoles = null;
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                code = "DUPLICATE_ID_CARD",
                message = $"Không thể phê duyệt! Số CCCD '{normIdCard}' đã bị trùng với một tài khoản khác trong hệ thống."
            });
        }

        return Ok(new
        {
            success = true,
            message = $"Đã phê duyệt hồ sơ KYC cho người dùng '{kyc.FullName}' thành công! Quyền Đăng tin BĐS đã được mở khóa.",
            user = new
            {
                user?.Id,
                user?.Email,
                user?.FullName,
                Role = user?.Role.ToString(),
                user?.IsVerified,
                user?.KycStatus
            }
        });
    }

    // 7. [ADMIN] TỪ CHỐI HỒ SƠ KYC (REJECT)
    [HttpPut("{id}/reject")]
    [Authorize]
    public async Task<IActionResult> RejectKyc(int id, [FromBody] RejectKycRequest req)
    {
        if (!IsAdmin())
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền từ chối KYC" });

        var kyc = await _context.KycRequests.Include(k => k.User).FirstOrDefaultAsync(k => k.Id == id);
        if (kyc == null) return NotFound(new { message = "Không tìm thấy hồ sơ KYC" });
        if (!string.Equals(kyc.Status, "PENDING", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = $"Hồ sơ KYC này đã được xử lý trước đó (Trạng thái: {kyc.Status})." });

        var adminUserId = GetCurrentUserId();
        var reason = !string.IsNullOrWhiteSpace(req?.Reason) 
            ? req.Reason.Trim() 
            : "Hình ảnh CCCD không rõ nét hoặc thông tin không trùng khớp";

        kyc.Status = "REJECTED";
        kyc.RejectReason = reason;
        kyc.ReviewedAt = DateTime.UtcNow;
        kyc.ReviewedBy = adminUserId;

        var user = kyc.User;
        if (user != null)
        {
            user.KycStatus = "Rejected";
            user.KycRejectReason = reason;
            user.IsVerified = false;
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Đã từ chối hồ sơ KYC. Lý do: '{reason}'"
        });
    }

    private static object FormatKycRowDto(KycListRow k, Dictionary<string, List<(int UserId, string Email)>>? ownerMap = null)
    {
        var norm = NormalizeIdCard(k.IdCardNumber);
        var otherOwners = (ownerMap != null && !string.IsNullOrEmpty(norm) && ownerMap.TryGetValue(norm, out var owners))
            ? owners.Where(o => o.UserId != k.UserId).ToList()
            : new List<(int UserId, string Email)>();

        var frontUrl = k.IdCardFront == "__BLOB__" ? $"/api/kyc/{k.Id}/photo/front" : k.IdCardFront;
        var backUrl = k.IdCardBack == "__BLOB__" ? $"/api/kyc/{k.Id}/photo/back" : k.IdCardBack;
        var brokerUrl = k.BrokerLicenseImage == "__BLOB__" ? $"/api/kyc/{k.Id}/photo/broker" : k.BrokerLicenseImage;

        return new
        {
            k.Id,
            k.UserId,
            k.UserEmail,
            k.FullName,
            k.Phone,
            k.IdCardNumber,
            IdCardFront = frontUrl,
            IdCardBack = backUrl,
            k.TaxCode,
            k.TaxType,
            k.RequestedRole,
            k.BrokerLicenseNumber,
            BrokerLicenseImage = brokerUrl,
            k.Status,
            k.RejectReason,
            k.CreatedAt,
            k.ReviewedAt,
            k.ReviewedBy,
            CurrentRole = k.UserRole?.ToString(),
            k.IsVerified,
            IsDuplicateIdCard = otherOwners.Count > 0,
            DuplicateUserEmail = otherOwners.FirstOrDefault().Email
        };
    }
}

public class SendOtpRequest
{
    public string Phone { get; set; } = string.Empty;
}

public class SubmitKycRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? OtpCode { get; set; }
    public string IdCardNumber { get; set; } = string.Empty;
    public string IdCardFront { get; set; } = string.Empty;
    public string IdCardBack { get; set; } = string.Empty;
    public string? TaxCode { get; set; }
    public string? TaxType { get; set; } = "Cá nhân";
    public string? RequestedRole { get; set; } = "Seller";
    public List<string>? RequestedRoles { get; set; }
    public string? BrokerLicenseNumber { get; set; }
    public string? BrokerLicenseImage { get; set; }
}

public class RejectKycRequest
{
    public string? Reason { get; set; }
}

