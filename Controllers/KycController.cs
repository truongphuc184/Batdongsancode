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
    private static readonly ConcurrentDictionary<string, (string Code, DateTime Expiry)> _otpCache = new();

    public KycController(AppDbContext context)
    {
        _context = context;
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

        // Tạo yêu cầu KYC mới
        var kyc = new KycRequest
        {
            UserId = user.Id,
            FullName = req.FullName.Trim(),
            Phone = phone,
            IdCardNumber = normalizedIdCard,
            IdCardFront = req.IdCardFront.Trim(),
            IdCardBack = req.IdCardBack.Trim(),
            TaxCode = string.IsNullOrWhiteSpace(req.TaxCode) ? null : req.TaxCode.Trim(),
            TaxType = string.IsNullOrWhiteSpace(req.TaxType) ? "Cá nhân" : req.TaxType.Trim(),
            RequestedRole = requestedRoleStr,
            BrokerLicenseNumber = string.IsNullOrWhiteSpace(req.BrokerLicenseNumber) ? null : req.BrokerLicenseNumber.Trim(),
            BrokerLicenseImage = string.IsNullOrWhiteSpace(req.BrokerLicenseImage) ? null : req.BrokerLicenseImage.Trim(),
            Status = "PENDING",
            CreatedAt = DateTime.UtcNow
        };

        _context.KycRequests.Add(kyc);

        // Cập nhật trạng thái người dùng
        user.FullName = req.FullName.Trim();
        user.Phone = phone;
        user.PhoneVerified = true;
        user.IdCardNumber = normalizedIdCard;
        user.IdCardFront = req.IdCardFront.Trim();
        user.IdCardBack = req.IdCardBack.Trim();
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

    // 3. XEM TRẠNG THÁI KYC CỦA TÔI
    [HttpGet("my-status")]
    [Authorize]
    public async Task<IActionResult> GetMyStatus()
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null) return NotFound();

        var latestKyc = await _context.KycRequests
            .Where(k => k.UserId == user.Id)
            .OrderByDescending(k => k.CreatedAt)
            .FirstOrDefaultAsync();

        return Ok(new
        {
            isVerified = user.IsVerified,
            kycStatus = user.KycStatus,
            phone = user.Phone,
            phoneVerified = user.PhoneVerified,
            idCardNumber = user.IdCardNumber,
            idCardFront = user.IdCardFront,
            idCardBack = user.IdCardBack,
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

    // 4. [ADMIN] DANH SÁCH HỒ SƠ KYC CHỜ DUYỆT (PENDING)
    [HttpGet("pending")]
    [Authorize]
    public async Task<IActionResult> GetPendingKyc()
    {
        if (!IsAdmin())
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền xem danh sách duyệt KYC" });

        var pendingList = await _context.KycRequests
            .Include(k => k.User)
            .Where(k => k.Status == "PENDING")
            .OrderByDescending(k => k.CreatedAt)
            .ToListAsync();

        var ownerMap = await BuildActiveIdCardOwnersMapAsync();
        return Ok(pendingList.Select(k => FormatKycDto(k, ownerMap)));
    }

    // 5. [ADMIN] TẤT CẢ HỒ SƠ KYC
    [HttpGet("all")]
    [Authorize]
    public async Task<IActionResult> GetAllKyc()
    {
        if (!IsAdmin())
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền xem danh sách duyệt KYC" });

        var allList = await _context.KycRequests
            .Include(k => k.User)
            .OrderByDescending(k => k.CreatedAt)
            .ToListAsync();

        var ownerMap = await BuildActiveIdCardOwnersMapAsync();
        return Ok(allList.Select(k => FormatKycDto(k, ownerMap)));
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

    private static object FormatKycDto(KycRequest k, Dictionary<string, List<(int UserId, string Email)>>? ownerMap = null)
    {
        var norm = NormalizeIdCard(k.IdCardNumber);
        var otherOwners = (ownerMap != null && !string.IsNullOrEmpty(norm) && ownerMap.TryGetValue(norm, out var owners))
            ? owners.Where(o => o.UserId != k.UserId).ToList()
            : new List<(int UserId, string Email)>();

        return new
        {
            k.Id,
            k.UserId,
            UserEmail = k.User?.Email,
            k.FullName,
            k.Phone,
            k.IdCardNumber,
            k.IdCardFront,
            k.IdCardBack,
            k.TaxCode,
            k.TaxType,
            k.RequestedRole,
            k.BrokerLicenseNumber,
            k.BrokerLicenseImage,
            k.Status,
            k.RejectReason,
            k.CreatedAt,
            k.ReviewedAt,
            k.ReviewedBy,
            CurrentRole = k.User?.Role.ToString(),
            IsVerified = k.User?.IsVerified ?? false,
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

