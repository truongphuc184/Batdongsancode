using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Batdongsancode.Data;
using Batdongsancode.Models;

namespace Batdongsancode.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LeadsController : ControllerBase
{
    private readonly AppDbContext _context;

    public LeadsController(AppDbContext context)
    {
        _context = context;
    }

    public class CreateLeadDto
    {
        public int ListingId { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string? CustomerEmail { get; set; }
        public string? Notes { get; set; }
    }

    public class UpdateLeadStatusDto
    {
        public string? Status { get; set; }
        public string? ResponseMessage { get; set; }
        public bool AppendReply { get; set; } = false;
    }

    public class SellerReplyLeadDto
    {
        public string? Message { get; set; }
        public string? Status { get; set; }
    }

    public class CustomerReplyLeadDto
    {
        public string? Message { get; set; }
    }

    private static string AppendTimestampedLine(string? existingRaw, string message, DateTime? legacySingleTimestampUtc, int maxChars = 4000)
    {
        var rawMsg = (message ?? string.Empty).Replace("\r\n", " ").Replace("\n", " ").Trim();
        var vnTime = DateTime.UtcNow.AddHours(7).ToString("HH:mm:ss dd/MM/yyyy");
        var entry = $"[Phản hồi {vnTime}]: {rawMsg}";
        var existing = (existingRaw ?? string.Empty).Trim();

        // Nếu dữ liệu cũ là 1 tin nhắn đơn thuần chưa gắn mốc thời gian, bảo toàn mốc thời gian gốc trước khi nối thêm tin mới
        if (!string.IsNullOrEmpty(existing) && legacySingleTimestampUtc.HasValue && !existing.StartsWith("[Phản hồi "))
        {
            var prevStamp = legacySingleTimestampUtc.Value.AddHours(7).ToString("HH:mm:ss dd/MM/yyyy");
            var safeExisting = existing.Replace("\r\n", " ").Replace("\n", " ").Trim();
            existing = $"[Phản hồi {prevStamp}]: {safeExisting}";
        }

        var combined = string.IsNullOrEmpty(existing) ? entry : $"{existing}\n{entry}";
        if (combined.Length <= maxChars) return combined;

        if (entry.Length >= maxChars)
            return entry.Substring(0, maxChars);

        var lines = combined.Split('\n');
        var kept = new System.Collections.Generic.List<string>();
        int totalLen = 0;
        for (int i = lines.Length - 1; i >= 0; i--)
        {
            int addLen = lines[i].Length + (kept.Count > 0 ? 1 : 0);
            if (totalLen + addLen > maxChars) break;
            kept.Insert(0, lines[i]);
            totalLen += addLen;
        }
        return kept.Count > 0 ? string.Join("\n", kept) : entry;
    }

    // 1. Khách hàng gửi yêu cầu tư vấn / Đặt lịch xem BĐS
    [HttpPost]
    public async Task<IActionResult> CreateLead([FromBody] CreateLeadDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.CustomerName) || string.IsNullOrWhiteSpace(dto.CustomerPhone))
            return BadRequest(new { message = "Vui lòng nhập họ tên và số điện thoại liên hệ" });

        var listing = await _context.Listings.FindAsync(dto.ListingId);
        if (listing == null)
            return NotFound(new { message = "Không tìm thấy bất động sản" });

        // Chặn không cho chủ tin (OwnerId) tự gửi yêu cầu tư vấn/đặt lịch vào chính tin đăng của mình
        var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value;
        User? callerUser = null;
        if (int.TryParse(subClaim, out var callerUserId))
        {
            if (listing.OwnerId == callerUserId)
            {
                return BadRequest(new { message = "Bạn là người đăng tin bất động sản này, không thể tự gửi yêu cầu tư vấn cho chính mình!" });
            }
            callerUser = await _context.Users.FindAsync(callerUserId);
            if (callerUser != null && !callerUser.IsActive)
            {
                return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể gửi yêu cầu tư vấn." });
            }
        }

        // Phân tách chặt chẽ nghiệp vụ mua/thuê theo loại tin đăng:
        // - Tin Bán (Sale) chỉ cho phép Người mua (Buyer) gửi yêu cầu
        // - Tin Cho thuê (Rent) chỉ cho phép Người thuê (Tenant) gửi yêu cầu
        var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value ?? User.FindFirst("role")?.Value;
        if (callerUser != null || !string.IsNullOrWhiteSpace(roleClaim))
        {
            bool isAdmin;
            bool hasBuyer;
            bool hasTenant;
            if (callerUser != null)
            {
                isAdmin = callerUser.Role.HasFlag(Role.Admin);
                hasBuyer = !isAdmin && callerUser.Role.HasFlag(Role.Buyer);
                hasTenant = !isAdmin && callerUser.Role.HasFlag(Role.Tenant);
            }
            else
            {
                var r = roleClaim!.ToLower();
                isAdmin = r.Contains("admin");
                hasBuyer = !isAdmin && r.Contains("buyer");
                hasTenant = !isAdmin && r.Contains("tenant");
            }

            if (isAdmin)
            {
                return StatusCode(403, new { message = "Tài khoản Quản trị viên (Admin) không sử dụng chức năng đăng ký xem nhà và nhận tư vấn!" });
            }

            if (listing.Type == PropertyType.Sale && !hasBuyer)
            {
                var msg = hasTenant
                    ? "Tin này là bất động sản Bán. Tài khoản Người thuê (Tenant) chỉ được gửi yêu cầu đối với tin Cho thuê, không thể gửi yêu cầu mua bất động sản!"
                    : "Chức năng đăng ký xem nhà và tư vấn mua BĐS chỉ áp dụng cho tài khoản Người mua (Buyer)!";
                return StatusCode(403, new { message = msg });
            }

            if (listing.Type == PropertyType.Rent && !hasTenant)
            {
                var msg = hasBuyer
                    ? "Tin này là bất động sản Cho thuê. Tài khoản Người mua (Buyer) chỉ được gửi yêu cầu đối với tin Bán, không thể gửi yêu cầu thuê bất động sản!"
                    : "Chức năng đăng ký xem phòng/nhà và tư vấn thuê BĐS chỉ áp dụng cho tài khoản Người thuê (Tenant)!";
                return StatusCode(403, new { message = msg });
            }
        }

        // Chặn nếu tin chưa duyệt công khai, chưa tới giờ đăng, hoặc đã hết hạn/kết thúc giao dịch
        if (listing.Status == ListingStatus.Sold || listing.Status == ListingStatus.Rented || listing.Status == ListingStatus.Closed)
        {
            return BadRequest(new { message = "Bất động sản này đã kết thúc giao dịch nên hệ thống đã tạm ngừng tiếp nhận đăng ký xem nhà mới." });
        }
        var nowUtc = DateTime.UtcNow;
        if (listing.Status != ListingStatus.Approved
            || (listing.ScheduledAt.HasValue && listing.ScheduledAt.Value > nowUtc)
            || (listing.ExpiresAt.HasValue && listing.ExpiresAt.Value <= nowUtc))
        {
            return BadRequest(new { message = "Tin đăng này chưa được công khai hoặc đã hết hạn hiển thị." });
        }

        var cleanName = dto.CustomerName.Trim();
        var cleanPhone = dto.CustomerPhone.Trim();
        var cleanNotes = dto.Notes?.Trim();
        if (cleanName.Length > 100) cleanName = cleanName[..100];
        if (cleanPhone.Length > 50) cleanPhone = cleanPhone[..50];
        if (cleanNotes != null && cleanNotes.Length > 500) cleanNotes = cleanNotes[..500];

        // Nếu người dùng đã đăng nhập, dùng chính Email của tài khoản đang đăng nhập để tránh giả mạo lịch sử my-sent-requests
        var resolvedEmail = callerUser != null
            ? callerUser.Email
            : (string.IsNullOrWhiteSpace(dto.CustomerEmail) ? null : dto.CustomerEmail.Trim());
        if (resolvedEmail != null && resolvedEmail.Length > 100) resolvedEmail = resolvedEmail[..100];

        var lead = new Lead
        {
            ListingId = dto.ListingId,
            OwnerId = listing.OwnerId,
            CustomerName = cleanName,
            CustomerPhone = cleanPhone,
            CustomerEmail = resolvedEmail,
            Notes = cleanNotes,
            Status = LeadStatus.NEW,
            CreatedAt = DateTime.UtcNow
        };

        _context.Leads.Add(lead);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Gửi yêu cầu liên hệ thành công! Người đăng sẽ liên hệ lại bạn sớm nhất.", leadId = lead.Id });
    }

    // 2. Môi giới / Người bán xem danh sách khách hàng quan tâm (CRM)
    [Authorize]
    [HttpGet("my-leads")]
    public async Task<IActionResult> GetMyLeads()
    {
        var userIdStr = User.FindFirst("sub")?.Value 
                     ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized(new { message = "Không xác định được danh tính người dùng" });

        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Id, u.IsActive, u.Role })
            .FirstOrDefaultAsync();
        if (user == null)
            return Unauthorized(new { message = "Không tìm thấy thông tin tài khoản người dùng" });
        if (!user.IsActive)
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể gửi phản hồi." });

        bool isAdmin = user.Role.HasFlag(Role.Admin);

        var query = _context.Leads
            .Include(ld => ld.Listing)
            .AsQueryable();

        // Nghiệp vụ phân quyền tiếp nhận yêu cầu xem nhà:
        // - Admin (Quản trị viên hệ thống): Có quyền quản lý toàn bộ dữ liệu, xem và kiểm tra tất cả các yêu cầu tư vấn / đặt lịch xem nhà gửi lên.
        // - Chủ BĐS / Cho thuê / Người bán / Môi giới: Nhận thông tin đăng ký xem nhà của khách hàng đối với bài đăng BĐS do chính mình niêm yết/phụ trách (OwnerId == userId).
        if (!isAdmin)
        {
            query = query.Where(ld => ld.OwnerId == userId);
        }

        var leadsRaw = await query
            .OrderByDescending(ld => ld.CreatedAt)
            .Select(ld => new
            {
                ld.Id,
                ld.ListingId,
                ListingTitle = ld.Listing != null ? ld.Listing.Title : "BĐS #" + ld.ListingId,
                ListingPrice = ld.Listing != null ? ld.Listing.Price : 0,
                ld.CustomerName,
                ld.CustomerPhone,
                ld.CustomerEmail,
                ld.Notes,
                Status = ld.Status.ToString(),
                ld.ResponseMessage,
                ld.RespondedAt,
                ld.CreatedAt
            })
            .ToListAsync();

        var emails = leadsRaw
            .Where(x => !string.IsNullOrWhiteSpace(x.CustomerEmail))
            .Select(x => x.CustomerEmail!.Trim().ToLower())
            .Distinct()
            .ToList();

        var userIdByEmail = emails.Count == 0
            ? new Dictionary<string, int>()
            : (await _context.Users
                .Where(u => u.IsActive && emails.Contains(u.Email.ToLower()))
                .Select(u => new { Email = u.Email.ToLower(), u.Id, u.Role })
                .ToListAsync())
                .Where(u => !u.Role.HasFlag(Role.Admin))
                .GroupBy(u => u.Email)
                .ToDictionary(g => g.Key, g => g.First().Id);

        var leads = leadsRaw.Select(ld => new
        {
            ld.Id,
            ld.ListingId,
            ld.ListingTitle,
            ld.ListingPrice,
            ld.CustomerName,
            ld.CustomerPhone,
            ld.CustomerEmail,
            CustomerUserId = !string.IsNullOrWhiteSpace(ld.CustomerEmail) && userIdByEmail.TryGetValue(ld.CustomerEmail.Trim().ToLower(), out var uid)
                ? uid
                : (int?)null,
            ld.Notes,
            ld.Status,
            ld.ResponseMessage,
            ld.RespondedAt,
            ld.CreatedAt
        }).ToList();

        return Ok(leads);
    }

    // 3. Khách hàng (Người mua / Người thuê) xem lịch sử yêu cầu tư vấn & phản hồi từ người bán
    [Authorize]
    [HttpGet("my-sent-requests")]
    public async Task<IActionResult> GetMySentRequests()
    {
        var userIdStr = User.FindFirst("sub")?.Value 
                     ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized(new { message = "Không xác định được danh tính người dùng" });

        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Id, u.IsActive, u.Email, u.Role })
            .FirstOrDefaultAsync();
        if (user == null)
            return Unauthorized(new { message = "Không tìm thấy thông tin tài khoản người dùng" });
        if (!user.IsActive)
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể gửi phản hồi." });

        var userEmail = (user.Email ?? string.Empty).Trim().ToLower();
        bool hasBuyer = user.Role.HasFlag(Role.Buyer);
        bool hasTenant = user.Role.HasFlag(Role.Tenant);

        var sentQuery = _context.Leads
            .Include(ld => ld.Listing)
            .Include(ld => ld.Owner)
            .Where(ld => ld.CustomerEmail != null && ld.CustomerEmail.ToLower() == userEmail);

        if (hasTenant && !hasBuyer)
        {
            sentQuery = sentQuery.Where(ld => ld.Listing != null && ld.Listing.Type == PropertyType.Rent);
        }
        else if (hasBuyer && !hasTenant)
        {
            sentQuery = sentQuery.Where(ld => ld.Listing != null && ld.Listing.Type == PropertyType.Sale);
        }

        var requestsRaw = await sentQuery
            .OrderByDescending(ld => ld.CreatedAt)
            .Select(ld => new
            {
                ld.Id,
                ld.ListingId,
                ListingTitle = ld.Listing != null ? ld.Listing.Title : "Bất động sản #" + ld.ListingId,
                ListingPrice = ld.Listing != null ? ld.Listing.Price : 0,
                ListingAddress = ld.Listing != null ? ld.Listing.Address : "",
                ListingCity = ld.Listing != null ? ld.Listing.City : "",
                ListingDistrict = ld.Listing != null ? ld.Listing.District : "",
                ListingType = ld.Listing != null ? ld.Listing.Type.ToString() : "Sale",
                ListingImage = ld.Listing != null && !string.IsNullOrEmpty(ld.Listing.ImageUrls)
                    ? ld.Listing.ImageUrls.Split(',', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
                    : null,
                RawOwnerId = ld.OwnerId,
                OwnerRole = ld.Owner != null ? ld.Owner.Role : (Role?)null,
                OwnerName = ld.Owner != null ? ld.Owner.FullName : "Người đăng tin",
                OwnerEmail = ld.Owner != null ? ld.Owner.Email : "",
                OwnerPhone = ld.Owner != null ? ld.Owner.Phone : "",
                ld.CustomerName,
                ld.CustomerPhone,
                ld.CustomerEmail,
                ld.Notes,
                Status = ld.Status.ToString(),
                ld.ResponseMessage,
                ld.RespondedAt,
                ld.CreatedAt
            })
            .ToListAsync();

        var requests = requestsRaw.Select(r => new
        {
            r.Id,
            r.ListingId,
            r.ListingTitle,
            r.ListingPrice,
            r.ListingAddress,
            r.ListingCity,
            r.ListingDistrict,
            r.ListingType,
            r.ListingImage,
            OwnerId = (r.OwnerRole.HasValue && !r.OwnerRole.Value.HasFlag(Role.Admin)) ? r.RawOwnerId : (int?)null,
            r.OwnerName,
            r.OwnerEmail,
            r.OwnerPhone,
            r.CustomerName,
            r.CustomerPhone,
            r.CustomerEmail,
            r.Notes,
            r.Status,
            r.ResponseMessage,
            r.RespondedAt,
            r.CreatedAt
        }).ToList();

        return Ok(requests);
    }

    // 4. Cập nhật trạng thái khách hàng & Gửi phản hồi lại cho khách
    [Authorize]
    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateLeadStatusDto dto)
    {
        var userIdStr = User.FindFirst("sub")?.Value 
                     ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized(new { message = "Không xác định được danh tính" });

        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Id, u.IsActive, u.Role })
            .FirstOrDefaultAsync();
        if (user == null) return Unauthorized();
        if (!user.IsActive) return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể cập nhật trạng thái khách hàng." });

        var lead = await _context.Leads.FindAsync(id);
        if (lead == null) return NotFound(new { message = "Không tìm thấy khách hàng" });

        bool isAdmin = user.Role.HasFlag(Role.Admin);
        if (lead.OwnerId != userId && !isAdmin)
            return Forbid();

        if (!string.IsNullOrWhiteSpace(dto.Status))
        {
            var rawSt = dto.Status.Trim();
            if (int.TryParse(rawSt, out _) || !Enum.TryParse<LeadStatus>(rawSt, true, out var parsedStatus))
            {
                return BadRequest(new { message = "Trạng thái chăm sóc khách hàng không hợp lệ (chỉ nhận NEW, CONSULTING, VIEWING, NEGOTIATING, DEALT, CANCELED)." });
            }
            lead.Status = parsedStatus;
        }

        if (dto.ResponseMessage != null)
        {
            var resp = dto.ResponseMessage.Trim();
            if (dto.AppendReply && !string.IsNullOrWhiteSpace(resp))
            {
                lead.ResponseMessage = AppendTimestampedLine(lead.ResponseMessage, resp, lead.RespondedAt ?? lead.CreatedAt, 4000);
            }
            else
            {
                lead.ResponseMessage = resp.Length > 4000 ? resp[..4000] : resp;
            }
            lead.RespondedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        return Ok(new { 
            message = "Đã cập nhật trạng thái và phản hồi khách hàng thành công!", 
            newStatus = lead.Status.ToString(),
            responseMessage = lead.ResponseMessage,
            respondedAt = lead.RespondedAt
        });
    }

    // 4b. Người bán / Cho thuê / Môi giới nhắn tin phản hồi nhiều lượt lại cho khách hàng (nối tiếp mốc thời gian, không ghi đè tin cũ)
    [Authorize]
    [HttpPut("{id}/seller-reply")]
    public async Task<IActionResult> SellerReply(int id, [FromBody] SellerReplyLeadDto dto)
    {
        var userIdStr = User.FindFirst("sub")?.Value
                     ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized(new { message = "Không xác định được danh tính" });

        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Id, u.IsActive, u.Role })
            .FirstOrDefaultAsync();
        if (user == null)
            return Unauthorized(new { message = "Không tìm thấy thông tin tài khoản người dùng" });
        if (!user.IsActive)
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể gửi phản hồi." });

        var lead = await _context.Leads.FindAsync(id);
        if (lead == null)
            return NotFound(new { message = "Không tìm thấy khách hàng" });

        bool isAdmin = user.Role.HasFlag(Role.Admin);
        if (lead.OwnerId != userId && !isAdmin)
            return Forbid();

        if (lead.Status == LeadStatus.CANCELED)
            return BadRequest(new { message = "Yêu cầu này đã hủy, vui lòng đổi trạng thái trước khi nhắn tin lại cho khách." });

        var rawMsg = (dto?.Message ?? string.Empty).Replace("\r\n", " ").Replace("\n", " ").Trim();
        if (string.IsNullOrWhiteSpace(rawMsg))
            return BadRequest(new { message = "Vui lòng nhập nội dung tin nhắn gửi tới khách hàng." });
        if (rawMsg.Length > 500)
            return BadRequest(new { message = "Mỗi lượt tin nhắn tối đa 500 ký tự." });

        if (!string.IsNullOrWhiteSpace(dto?.Status))
        {
            var rawSt = dto.Status.Trim();
            if (!int.TryParse(rawSt, out _) && Enum.TryParse<LeadStatus>(rawSt, true, out var parsedStatus))
            {
                lead.Status = parsedStatus;
            }
        }

        lead.ResponseMessage = AppendTimestampedLine(lead.ResponseMessage, rawMsg, lead.RespondedAt ?? lead.CreatedAt, 4000);
        lead.RespondedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Đã gửi tin nhắn tới khách hàng thành công!",
            newStatus = lead.Status.ToString(),
            responseMessage = lead.ResponseMessage,
            respondedAt = lead.RespondedAt
        });
    }

    // 5. Khách hàng (Người mua / Người thuê) phản hồi lại Người bán / Cho thuê (lưu nối tiếp trong Leads.Notes)
    [Authorize]
    [HttpPut("{id}/customer-reply")]
    public async Task<IActionResult> CustomerReply(int id, [FromBody] CustomerReplyLeadDto dto)
    {
        var userIdStr = User.FindFirst("sub")?.Value
                     ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized(new { message = "Không xác định được danh tính" });

        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Id, u.IsActive, u.Email })
            .FirstOrDefaultAsync();
        if (user == null)
            return Unauthorized(new { message = "Không tìm thấy thông tin tài khoản người dùng" });
        if (!user.IsActive)
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể gửi phản hồi." });

        var lead = await _context.Leads.FindAsync(id);
        if (lead == null)
            return NotFound(new { message = "Không tìm thấy yêu cầu liên hệ" });

        var userEmail = (user.Email ?? string.Empty).Trim().ToLower();
        var leadEmail = (lead.CustomerEmail ?? string.Empty).Trim().ToLower();
        if (string.IsNullOrEmpty(userEmail) || leadEmail != userEmail)
            return Forbid();

        if (lead.Status == LeadStatus.CANCELED || lead.Status == LeadStatus.DEALT)
            return BadRequest(new { message = "Yêu cầu này đã kết thúc hoặc đã hủy, không thể gửi thêm phản hồi." });

        var rawMsg = (dto?.Message ?? string.Empty).Replace("\r\n", " ").Replace("\n", " ").Trim();
        if (string.IsNullOrWhiteSpace(rawMsg))
            return BadRequest(new { message = "Vui lòng nhập nội dung phản hồi." });
        if (rawMsg.Length > 500)
            return BadRequest(new { message = "Mỗi lượt tin nhắn tối đa 500 ký tự." });

        lead.Notes = AppendTimestampedLine(lead.Notes, rawMsg, null, 4000);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Đã gửi phản hồi tới người bán thành công!",
            notes = lead.Notes
        });
    }
}

