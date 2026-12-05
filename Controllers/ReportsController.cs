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
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ReportsController(AppDbContext context)
    {
        _context = context;
    }

    public class CreateReportDto
    {
        public int ListingId { get; set; }
        public string? Reason { get; set; }
        public string? Details { get; set; }
        public string? ReporterName { get; set; }
        public string? ReporterPhone { get; set; }
    }

    public class ResolveReportDto
    {
        public string? Action { get; set; } // "HideListing" hoặc "Dismiss"
        public string? AdminNote { get; set; }
    }

    // 1. Gửi báo cáo tin đăng vi phạm
    [HttpPost]
    public async Task<IActionResult> CreateReport([FromBody] CreateReportDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Reason))
            return BadRequest(new { message = "Vui lòng chọn lý do báo cáo vi phạm" });

        var listing = await _context.Listings.FindAsync(dto.ListingId);
        if (listing == null)
            return NotFound(new { message = "Không tìm thấy bất động sản cần báo cáo" });

        var report = new Report
        {
            ListingId = dto.ListingId,
            Reason = dto.Reason.Trim(),
            Details = dto.Details?.Trim(),
            ReporterName = dto.ReporterName?.Trim(),
            ReporterPhone = dto.ReporterPhone?.Trim(),
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        _context.Reports.Add(report);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Đã gửi báo cáo vi phạm tới Ban quản trị. Cảm ơn sự đóng góp của bạn!" });
    }

    // 2. Admin xem danh sách báo cáo vi phạm
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetAllReports()
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value 
                ?? User.FindFirst("role")?.Value;
        bool isAdmin = role != null && role.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase));
        if (!isAdmin)
            return StatusCode(403, new { message = "Chỉ Admin mới có quyền xem báo cáo vi phạm" });

        var reports = await _context.Reports
            .Include(r => r.Listing)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.Id,
                r.ListingId,
                ListingTitle = r.Listing != null ? r.Listing.Title : "BĐS #" + r.ListingId,
                r.Reason,
                r.Details,
                r.ReporterName,
                r.ReporterPhone,
                r.Status,
                r.CreatedAt
            })
            .ToListAsync();

        return Ok(reports);
    }

    // 2.1 Người đăng tin xem các báo cáo vi phạm liên quan tới tin đăng của chính mình (ẩn danh tính người báo cáo)
    [Authorize]
    [HttpGet("my-listing-reports")]
    public async Task<IActionResult> GetMyListingReports()
    {
        var userIdStr = User.FindFirst("sub")?.Value
                     ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
            return Unauthorized(new { message = "Không xác định được danh tính người dùng" });

        var myReports = await _context.Reports
            .Include(r => r.Listing)
            .Where(r => r.Listing != null
                     && r.Listing.OwnerId == userId
                     && (r.Status == "Pending" || r.Status == "Resolved"))
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.Id,
                r.ListingId,
                ListingTitle = r.Listing != null ? r.Listing.Title : "BĐS #" + r.ListingId,
                ListingStatus = r.Listing != null ? r.Listing.Status.ToString() : "Unknown",
                ListingRejectReason = r.Listing != null ? r.Listing.RejectReason : null,
                r.Reason,
                r.Details,
                r.Status,
                r.CreatedAt
            })
            .ToListAsync();

        return Ok(myReports);
    }

    // 3. Admin xử lý báo cáo (Gỡ tin hoặc Bác bỏ báo cáo)
    [Authorize]
    [HttpPut("{id}/resolve")]
    public async Task<IActionResult> ResolveReport(int id, [FromBody] ResolveReportDto dto)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value 
                ?? User.FindFirst("role")?.Value;
        bool isAdmin = role != null && role.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase));
        if (!isAdmin)
            return StatusCode(403, new { message = "Chỉ Admin mới có quyền xử lý báo cáo" });

        var report = await _context.Reports.Include(r => r.Listing).FirstOrDefaultAsync(r => r.Id == id);
        if (report == null)
            return NotFound(new { message = "Không tìm thấy báo cáo vi phạm" });

        if (dto.Action == "HideListing" || dto.Action == "RejectListing")
        {
            report.Status = "Resolved";
            if (report.Listing != null)
            {
                report.Listing.Status = ListingStatus.Rejected; // Gỡ tin vi phạm (chuyển sang Rejected để ẩn khỏi trang chủ)
                var extraNote = string.IsNullOrWhiteSpace(dto.AdminNote) ? "" : $" — Ghi chú QTV: {dto.AdminNote.Trim()}";
                report.Listing.RejectReason = $"Tin bị gỡ do báo cáo vi phạm ({report.Reason}){extraNote}";
                report.Listing.UpdatedAt = DateTime.UtcNow;

                // Đồng thời giải quyết tất cả các báo cáo Pending khác của cùng listing này
                var otherReports = await _context.Reports
                    .Where(r => r.ListingId == report.ListingId && r.Id != report.Id && r.Status == "Pending")
                    .ToListAsync();
                foreach (var other in otherReports)
                {
                    other.Status = "Resolved";
                }
            }
        }
        else
        {
            report.Status = "Dismissed"; // Bác bỏ / Bỏ qua báo cáo không đúng
        }

        await _context.SaveChangesAsync();
        var msg = (dto.Action == "HideListing" || dto.Action == "RejectListing")
            ? "Đã xác nhận vi phạm, gỡ tin khỏi trang chủ và gửi thông báo lý do tới người đăng tin!"
            : "Đã bỏ qua báo cáo vi phạm này.";
        return Ok(new { message = msg, status = report.Status });
    }
}

