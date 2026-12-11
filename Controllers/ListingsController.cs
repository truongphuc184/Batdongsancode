using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Batdongsancode.Models;
using Batdongsancode.Services.Interfaces;
using Batdongsancode.Data;
using Batdongsancode.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Batdongsancode.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ListingsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ListingsController(AppDbContext context)
    {
        _context = context;
    }

    private bool IsAdminClaim()
    {
        var roleClaim = User.FindFirst("role")?.Value
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        return roleClaim != null && roleClaim
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase));
    }

    // 1. Lấy danh sách tin đã được duyệt (Hiển thị trang chủ)
    // Sắp xếp: Tin VIP/Đẩy tin lên đầu (PriorityTime), sau đó đến ngày tạo
    // Gom nhóm khử trùng lặp theo PropertyFingerprint
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PropertyType? type, [FromQuery] string? city)
    {
        var nowUtc = DateTime.UtcNow;
        var query = _context.Listings
            .Where(l => l.Status == ListingStatus.Approved
                     && (l.ScheduledAt == null || l.ScheduledAt <= nowUtc)
                     && (l.ExpiresAt == null || l.ExpiresAt > nowUtc));

        if (type.HasValue)
            query = query.Where(l => l.Type == type.Value);

        if (!string.IsNullOrWhiteSpace(city))
            query = query.Where(l => l.City.Contains(city));

        var listings = await ProjectLightweight(query).ToListAsync();

        return Ok(DeduplicateAndMap(listings, null));
    }

    // 1.1 Thống kê xu hướng thị trường & Phân loại loại hình BĐS (Market Analytics & Trend Dashboard)
    [HttpGet("market-trends")]
    public async Task<IActionResult> GetMarketTrends()
    {
        var allListings = await _context.Listings
            .AsNoTracking()
            .Select(l => new
            {
                l.Title,
                l.Description,
                l.Status,
                l.Type,
                l.Price,
                l.Area
            })
            .ToListAsync();

        string ClassifyListing(string title, string desc)
        {
            var text = ((title ?? "") + " " + (desc ?? "")).ToLower();
            if (text.Contains("căn hộ") || text.Contains("chung cư") || text.Contains("duplex") || text.Contains("penthouse") || text.Contains("studio") || text.Contains("officetel"))
                return "Căn hộ / Chung cư";
            if (text.Contains("biệt thự") || text.Contains("villa") || text.Contains("dinh thự"))
                return "Biệt thự";
            if (text.Contains("nhà phố") || text.Contains("liền kề") || text.Contains("nhà riêng") || text.Contains("nguyên căn") || text.Contains("nhà ngõ"))
                return "Nhà phố / Nhà riêng";
            if (text.Contains("đất nền") || text.Contains("lô đất") || text.Contains("thổ cư") || text.Contains("đất dự án"))
                return "Đất nền";
            if (text.Contains("mặt bằng") || text.Contains("shophouse") || text.Contains("cửa hàng") || text.Contains("kiot"))
                return "Mặt bằng / Shophouse";
            if (text.Contains("nhà xưởng") || text.Contains("kho bãi") || text.Contains("kho") || text.Contains("xưởng"))
                return "Kho xưởng / Bãi";
            return "Bất động sản khác";
        }

        var total = allListings.Count;
        var approvedTotal = allListings.Count(l => l.Status == ListingStatus.Approved);
        var pendingTotal = allListings.Count(l => l.Status == ListingStatus.Pending);
        var rejectedTotal = allListings.Count(l => l.Status == ListingStatus.Rejected);
        var totalSale = allListings.Count(l => l.Type == PropertyType.Sale);
        var totalRent = allListings.Count(l => l.Type == PropertyType.Rent);

        var groups = allListings
            .GroupBy(l => ClassifyListing(l.Title, l.Description))
            .Select(g =>
            {
                var count = g.Count();
                var pct = total > 0 ? Math.Round((double)count / total * 100, 1) : 0;
                var saleCount = g.Count(l => l.Type == PropertyType.Sale);
                var rentCount = g.Count(l => l.Type == PropertyType.Rent);
                var approvedCount = g.Count(l => l.Status == ListingStatus.Approved);
                var pendingCount = g.Count(l => l.Status == ListingStatus.Pending);
                var avgPriceSale = g.Where(l => l.Type == PropertyType.Sale && l.Price > 0).Select(l => l.Price).DefaultIfEmpty(0).Average();
                var avgPriceRent = g.Where(l => l.Type == PropertyType.Rent && l.Price > 0).Select(l => l.Price).DefaultIfEmpty(0).Average();
                var avgArea = g.Where(l => (l.Area ?? 0) > 0).Select(l => l.Area!.Value).DefaultIfEmpty(0).Average();

                string icon = g.Key switch
                {
                    "Căn hộ / Chung cư" => "🏢",
                    "Biệt thự" => "🏰",
                    "Nhà phố / Nhà riêng" => "🏡",
                    "Đất nền" => "🏞️",
                    "Mặt bằng / Shophouse" => "🏬",
                    "Kho xưởng / Bãi" => "🏭",
                    _ => "🏠"
                };

                return new
                {
                    Category = g.Key,
                    Icon = icon,
                    Count = count,
                    Percentage = pct,
                    SaleCount = saleCount,
                    RentCount = rentCount,
                    ApprovedCount = approvedCount,
                    PendingCount = pendingCount,
                    AvgPriceSale = Math.Round(avgPriceSale, 0),
                    AvgPriceRent = Math.Round(avgPriceRent, 0),
                    AvgArea = Math.Round(avgArea, 1)
                };
            })
            .OrderByDescending(x => x.Count)
            .ToList();

        var top = groups.FirstOrDefault();

        return Ok(new
        {
            TotalListings = total,
            ApprovedListings = approvedTotal,
            PendingListings = pendingTotal,
            RejectedListings = rejectedTotal,
            TotalSale = totalSale,
            TotalRent = totalRent,
            TopCategory = top?.Category ?? "Chưa có",
            TopCategoryIcon = top?.Icon ?? "🏢",
            TopCategoryCount = top?.Count ?? 0,
            TopCategoryPercentage = top?.Percentage ?? 0,
            Categories = groups
        });
    }

    // 2. Tìm kiếm BĐS nâng cao & Sắp xếp
    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? keyword,
        [FromQuery] string? city,
        [FromQuery] PropertyType? type,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] double? minArea,
        [FromQuery] double? maxArea,
        [FromQuery] int? bedrooms,
        [FromQuery] int? bathrooms,
        [FromQuery] string? direction,
        [FromQuery] string? category,
        [FromQuery] string? legal,
        [FromQuery] string? furniture,
        [FromQuery] string? project,
        [FromQuery] bool? isVip,
        [FromQuery] int? minBedrooms,
        [FromQuery] int? maxBedrooms,
        [FromQuery] string? sortBy)
    {
        var nowUtc = DateTime.UtcNow;
        var query = _context.Listings
            .Where(l => l.Status == ListingStatus.Approved
                     && (l.ScheduledAt == null || l.ScheduledAt <= nowUtc)
                     && (l.ExpiresAt == null || l.ExpiresAt > nowUtc));

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();
            query = query.Where(l => l.Title.ToLower().Contains(kw) 
                                  || l.Description.ToLower().Contains(kw) 
                                  || l.Address.ToLower().Contains(kw) 
                                  || l.District.ToLower().Contains(kw));
        }

        if (!string.IsNullOrWhiteSpace(city))
            query = query.Where(l => l.City.ToLower().Contains(city.ToLower()));

        if (type.HasValue)
            query = query.Where(l => l.Type == type.Value);

        if (isVip.HasValue && isVip.Value)
            query = query.Where(l => l.IsVip == true || l.VipTier > 0);

        if (minPrice.HasValue && minPrice.Value > 0)
            query = query.Where(l => l.Price >= minPrice.Value);

        if (maxPrice.HasValue && maxPrice.Value > 0)
            query = query.Where(l => l.Price <= maxPrice.Value);

        if (minArea.HasValue && minArea.Value > 0)
            query = query.Where(l => (l.Area ?? 0) >= minArea.Value);

        if (maxArea.HasValue && maxArea.Value > 0)
            query = query.Where(l => (l.Area ?? 0) <= maxArea.Value);

        if (bedrooms.HasValue && bedrooms.Value > 0)
            query = query.Where(l => (l.Bedrooms ?? 0) >= bedrooms.Value);

        if (minBedrooms.HasValue && minBedrooms.Value > 0)
            query = query.Where(l => (l.Bedrooms ?? 0) >= minBedrooms.Value);

        if (maxBedrooms.HasValue && maxBedrooms.Value > 0)
            query = query.Where(l => (l.Bedrooms ?? 0) <= maxBedrooms.Value);

        if (bathrooms.HasValue && bathrooms.Value > 0)
            query = query.Where(l => (l.Bathrooms ?? 0) >= bathrooms.Value);

        if (!string.IsNullOrWhiteSpace(direction))
            query = query.Where(l => l.Direction == direction);

        if (!string.IsNullOrWhiteSpace(category))
        {
            var cat = category.Trim().ToLower();
            query = query.Where(l => l.Title.ToLower().Contains(cat) || l.Description.ToLower().Contains(cat));
        }

        if (!string.IsNullOrWhiteSpace(legal))
        {
            var leg = legal.Trim().ToLower();
            query = query.Where(l => l.Title.ToLower().Contains(leg) || l.Description.ToLower().Contains(leg));
        }

        if (!string.IsNullOrWhiteSpace(furniture))
        {
            var furn = furniture.Trim().ToLower();
            query = query.Where(l => l.Title.ToLower().Contains(furn) || l.Description.ToLower().Contains(furn));
        }

        if (!string.IsNullOrWhiteSpace(project))
        {
            var proj = project.Trim().ToLower();
            query = query.Where(l => l.Title.ToLower().Contains(proj) || l.Description.ToLower().Contains(proj) || l.Address.ToLower().Contains(proj));
        }

        var results = await ProjectLightweight(query).ToListAsync();
        return Ok(DeduplicateAndMap(results, sortBy));
    }

    // 3.0 API Tăng lượt xem tin đăng (Được gọi có kiểm soát từ Frontend theo Session để chống spam F5)
    [HttpPost("{id}/view")]
    public async Task<IActionResult> IncrementViewCount(int id)
    {
        var listing = await _context.Listings.FindAsync(id);
        if (listing == null) return NotFound(new { message = "Không tìm thấy bất động sản" });

        // Chặn người lạ xem trực tiếp tin chưa duyệt, bị từ chối, chưa tới giờ hẹn hoặc đã hết hạn (chỉ Chủ tin & Admin được xem)
        var nowVisibilityCheck = DateTime.UtcNow;
        bool isPubliclyVisible = listing.Status == ListingStatus.Sold
            || listing.Status == ListingStatus.Rented
            || listing.Status == ListingStatus.Closed
            || (listing.Status == ListingStatus.Approved
                && (!listing.ScheduledAt.HasValue || listing.ScheduledAt.Value <= nowVisibilityCheck)
                && (!listing.ExpiresAt.HasValue || listing.ExpiresAt.Value > nowVisibilityCheck));
        if (!isPubliclyVisible)
        {
            var callerId = GetCurrentUserId();
            if (!IsAdminClaim() && (!callerId.HasValue || callerId.Value != listing.OwnerId))
            {
                return NotFound(new { message = "Tin đăng này chưa được công khai hoặc đã hết hạn." });
            }
        }

        listing.ViewCount = (listing.ViewCount ?? 0) + 1;
        await _context.SaveChangesAsync();
        return Ok(new { success = true, viewCount = listing.ViewCount });
    }

    // 3. Xem chi tiết BĐS (hỗ trợ cờ countView, mặc định false để tránh F5 spam viewCount)
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id, [FromQuery] bool countView = false)
    {
        var listing = await ProjectLightweight(_context.Listings)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (listing == null) return NotFound(new { message = "Không tìm thấy bất động sản" });

        // Chặn người lạ xem trực tiếp tin chưa duyệt, bị từ chối, chưa tới giờ hẹn hoặc đã hết hạn (chỉ Chủ tin & Admin được xem)
        var nowVisibilityCheck = DateTime.UtcNow;
        bool isPubliclyVisible = listing.Status == ListingStatus.Sold
            || listing.Status == ListingStatus.Rented
            || listing.Status == ListingStatus.Closed
            || (listing.Status == ListingStatus.Approved
                && (!listing.ScheduledAt.HasValue || listing.ScheduledAt.Value <= nowVisibilityCheck)
                && (!listing.ExpiresAt.HasValue || listing.ExpiresAt.Value > nowVisibilityCheck));
        if (!isPubliclyVisible)
        {
            var callerId = GetCurrentUserId();
            if (!IsAdminClaim() && (!callerId.HasValue || callerId.Value != listing.OwnerId))
            {
                return NotFound(new { message = "Tin đăng này chưa được công khai hoặc đã hết hạn." });
            }
        }

        // Tăng viewCount có kiểm soát (chống thao túng F5 ảo)
        if (countView)
        {
            await _context.Listings
                .Where(l => l.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.ViewCount, l => (l.ViewCount ?? 0) + 1));
            listing.ViewCount = (listing.ViewCount ?? 0) + 1;
        }

        // Lấy danh sách các tin đăng khác của cùng BĐS (cùng PropertyFingerprint, khác Id, Status = Approved)
        var otherListings = new List<object>();
        object? counterpartListing = null;

        if (!string.IsNullOrWhiteSpace(listing.PropertyFingerprint))
        {
            var nowUtc = DateTime.UtcNow;
            var others = await ProjectLightweight(_context.Listings
                .Where(l => l.Status == ListingStatus.Approved 
                         && l.PropertyFingerprint == listing.PropertyFingerprint 
                         && l.Id != id
                         && (l.ScheduledAt == null || l.ScheduledAt <= nowUtc)
                         && (l.ExpiresAt == null || l.ExpiresAt > nowUtc)))
                .OrderByDescending(l => l.IsVip ?? false)
                .ThenByDescending(l => l.PriorityTime ?? DateTime.MinValue)
                .ThenBy(l => l.Price)
                .ToListAsync();

            otherListings = others.Select(o => new
            {
                o.Id,
                o.Title,
                o.Price,
                Type = o.Type.ToString(),
                o.IsVip,
                o.IsVerified,
                o.PriorityTime,
                o.CreatedAt,
                OwnerId = o.OwnerId,
                OwnerName = o.Owner?.FullName ?? "Thành viên BĐS",
                OwnerPhone = o.Owner?.Phone ?? "",
                OwnerRole = o.Owner?.Role.ToString() ?? "Seller",
                IsOwnerVerified = o.Owner?.IsVerified ?? false
            }).Cast<object>().ToList();

            // Tìm tin đăng đối ứng khác loại (Sale <-> Rent) của cùng BĐS
            var counterpart = others.FirstOrDefault(o => o.Type != listing.Type);
            if (counterpart != null)
            {
                counterpartListing = new
                {
                    counterpart.Id,
                    counterpart.Title,
                    counterpart.Price,
                    Type = counterpart.Type.ToString(),
                    OwnerName = counterpart.Owner?.FullName ?? "Thành viên BĐS",
                    OwnerRole = counterpart.Owner?.Role.ToString() ?? "Seller",
                    IsOwnerVerified = counterpart.Owner?.IsVerified ?? false
                };
            }
        }

        return Ok(new
        {
            listing.Id,
            listing.Title,
            listing.Description,
            listing.Address,
            listing.City,
            listing.District,
            listing.Direction,
            listing.Price,
            listing.Area,
            listing.Bedrooms,
            listing.Bathrooms,
            listing.ImageUrls,
            listing.IsVip,
            listing.IsVerified,
            listing.ViewCount,
            Type = listing.Type.ToString(),
            Status = listing.Status.ToString(),
            listing.RejectReason,
            listing.OwnerId,
            listing.ScheduledAt,
            listing.DisplayDays,
            listing.ExpiresAt,
            IsScheduled = listing.ScheduledAt.HasValue && listing.ScheduledAt.Value > DateTime.UtcNow,
            listing.CreatedAt,
            listing.UpdatedAt,
            listing.PropertyFingerprint,
            OwnerName = listing.Owner?.FullName,
            OwnerEmail = listing.Owner?.Email,
            OwnerPhone = listing.Owner?.Phone,
            OwnerAvatar = listing.Owner?.AvatarUrl,
            OwnerRole = listing.Owner?.Role.ToString(),
            IsOwnerVerified = listing.Owner?.IsVerified ?? false,
            OtherListings = otherListings,
            CounterpartListing = counterpartListing
        });
    }

    // 3.1 Gợi ý Bất động sản tương tự (GET /api/listings/{id}/similar)
    [HttpGet("{id}/similar")]
    public async Task<IActionResult> GetSimilar(int id)
    {
        var current = await _context.Listings.FindAsync(id);
        if (current == null) return NotFound(new { message = "Không tìm thấy bất động sản" });

        var currentPrice = current.Price;
        var currentArea = current.Area ?? 0;
        var currentCity = (current.City ?? "").Trim().ToLower();
        var currentDistrict = (current.District ?? "").Trim().ToLower();

        // 1. Bắt buộc cùng Type (Sale hoặc Rent), cùng City, Status = Approved, loại trừ chính tin hiện tại Id != id
        var nowUtc = DateTime.UtcNow;
        var query = _context.Listings
            .Where(l => l.Status == ListingStatus.Approved 
                     && l.Id != id 
                     && l.Type == current.Type
                     && (l.ScheduledAt == null || l.ScheduledAt <= nowUtc)
                     && (l.ExpiresAt == null || l.ExpiresAt > nowUtc));

        // 2. Loại trừ các tin có cùng PropertyFingerprint nếu khác null
        if (!string.IsNullOrWhiteSpace(current.PropertyFingerprint))
        {
            query = query.Where(l => l.PropertyFingerprint != current.PropertyFingerprint);
        }

        var candidateList = await ProjectLightweight(query).ToListAsync();

        // Lọc theo City (case-insensitive)
        candidateList = candidateList
            .Where(l => (l.City ?? "").Trim().ToLower() == currentCity)
            .ToList();

        // 3. Ưu tiên cùng District (Quận/Huyện), sắp xếp theo ABS(Price - currentPrice) và ABS(Area - currentArea)
        var sameDistrict = candidateList
            .Where(l => !string.IsNullOrWhiteSpace(l.District) && l.District.Trim().ToLower() == currentDistrict)
            .OrderBy(l => Math.Abs(l.Price - currentPrice))
            .ThenBy(l => Math.Abs((l.Area ?? 0) - currentArea))
            .ThenByDescending(l => l.IsVip ?? false)
            .ToList();

        var result = new List<Listing>(sameDistrict.Take(4));

        // 4. Nếu cùng quận không đủ 4 tin, tự động lấy thêm các tin cùng City và cùng Type có giá gần nhất để bù cho đủ 4 thẻ
        if (result.Count < 4)
        {
            var remainingCount = 4 - result.Count;
            var otherDistricts = candidateList
                .Where(l => string.IsNullOrWhiteSpace(l.District) || l.District.Trim().ToLower() != currentDistrict)
                .OrderBy(l => Math.Abs(l.Price - currentPrice))
                .ThenBy(l => Math.Abs((l.Area ?? 0) - currentArea))
                .ThenByDescending(l => l.IsVip ?? false)
                .Take(remainingCount)
                .ToList();

            result.AddRange(otherDistricts);
        }

        return Ok(result.Select(l => MapToListingDto(l)));
    }

    // 4. Lấy danh sách tin của chính người đăng (Người bán/Cho thuê/Môi giới)
    [HttpGet("my-listings")]
    [Authorize]
    public async Task<IActionResult> GetMyListings()
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var listings = await ProjectLightweight(_context.Listings
            .Where(l => l.OwnerId == userId.Value))
            .OrderByDescending(l => l.CreatedAt ?? DateTime.MinValue)
            .ToListAsync();

        // Nhóm các tin của user theo PropertyFingerprint để tìm cặp Bán - Thuê
        var fpGroups = listings
            .Where(l => !string.IsNullOrWhiteSpace(l.PropertyFingerprint))
            .GroupBy(l => l.PropertyFingerprint!)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Lấy thống kê báo cáo vi phạm cho các tin của người đăng (không lộ thông tin người tố cáo)
        var myListingIds = listings.Select(l => l.Id).ToList();
        var reportsByListing = myListingIds.Count == 0
            ? new Dictionary<int, List<Report>>()
            : (await _context.Reports.AsNoTracking()
                .Where(r => myListingIds.Contains(r.ListingId) && (r.Status == "Pending" || r.Status == "Resolved"))
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync())
                .GroupBy(r => r.ListingId)
                .ToDictionary(g => g.Key, g => g.ToList());

        var result = listings.Select(l =>
        {
            var counterpart = (!string.IsNullOrWhiteSpace(l.PropertyFingerprint) && fpGroups.TryGetValue(l.PropertyFingerprint, out var groupItems))
                ? groupItems.FirstOrDefault(x => x.Id != l.Id && x.Type != l.Type && (x.Status == ListingStatus.Approved || x.Status == ListingStatus.Pending))
                : null;
            reportsByListing.TryGetValue(l.Id, out var lReports);
            var pendingRepCount = lReports?.Count(r => r.Status == "Pending") ?? 0;
            var resolvedRepCount = lReports?.Count(r => r.Status == "Resolved") ?? 0;
            var latestRep = lReports?.FirstOrDefault();

            return new
            {
                l.Id,
                l.Title,
                Description = l.Description ?? "",
                Address = l.Address ?? "",
                City = l.City ?? "",
                District = l.District ?? "",
                Direction = l.Direction ?? "",
                l.Price,
                Area = l.Area ?? 0,
                Bedrooms = l.Bedrooms ?? 0,
                Bathrooms = l.Bathrooms ?? 0,
                ImageUrls = l.ImageUrls ?? "",
                IsVip = ResolveVipRank(l) > 0,
                VipTier = ResolveVipRank(l),
                IsVerified = l.IsVerified ?? true,
                ViewCount = l.ViewCount ?? 0,
                l.PriorityTime,
                PushedAt = l.PriorityTime,
                l.AutoPushEnabled,
                l.AutoPushTimes,
                l.AutoPushPerDay,
                l.AutoPushUseWallet,
                l.LastAutoPushedAt,
                l.AutoPushCountToday,
                RejectReason = l.RejectReason ?? "",
                PendingReportCount = pendingRepCount,
                ResolvedReportCount = resolvedRepCount,
                LatestReportReason = latestRep?.Reason,
                LatestReportDetails = latestRep?.Details,
                LatestReportStatus = latestRep?.Status,
                LatestReportAt = latestRep?.CreatedAt,
                Type = l.Type.ToString(),
                Status = l.Status.ToString(),
                l.OwnerId,
                l.ScheduledAt,
                l.DisplayDays,
                l.ExpiresAt,
                IsScheduled = l.ScheduledAt.HasValue && l.ScheduledAt.Value > DateTime.UtcNow,
                CreatedAt = l.CreatedAt ?? DateTime.UtcNow,
                l.UpdatedAt,
                OwnerName = l.Owner?.FullName,
                OwnerPhone = l.Owner?.Phone,
                OwnerRole = l.Owner?.Role.ToString(),
                PropertyFingerprint = l.PropertyFingerprint,
                HasCounterpart = counterpart != null,
                CounterpartId = counterpart?.Id,
                CounterpartTitle = counterpart?.Title,
                CounterpartPrice = counterpart?.Price,
                CounterpartType = counterpart?.Type.ToString(),
                CounterpartStatus = counterpart?.Status.ToString()
            };
        });

        return Ok(result);
    }

    // 5. [ADMIN] Lấy danh sách tin chờ duyệt
    [HttpGet("pending")]
    [Authorize]
    public async Task<IActionResult> GetPendingListings()
    {
        if (!IsAdminClaim())
            return Forbid();

        var listings = await ProjectLightweight(_context.Listings
            .Where(l => l.Status == ListingStatus.Pending))
            .OrderByDescending(l => l.CreatedAt ?? DateTime.MinValue)
            .ToListAsync();

        return Ok(listings.Select(l => MapToListingDto(l)));
    }

    // 5.1 [ADMIN] Lấy toàn bộ tin đã duyệt (bao gồm cả tin hẹn giờ sắp công khai & tin đang hiển thị)
    [HttpGet("admin-approved")]
    [Authorize]
    public async Task<IActionResult> GetAdminApprovedListings()
    {
        if (!IsAdminClaim())
            return Forbid();

        var nowUtc = DateTime.UtcNow;
        var listings = await ProjectLightweight(_context.Listings
            .Where(l => l.Status == ListingStatus.Approved
                     && (l.ExpiresAt == null || l.ExpiresAt > nowUtc)))
            .OrderByDescending(l => l.PriorityTime ?? l.CreatedAt ?? DateTime.MinValue)
            .ToListAsync();

        return Ok(listings.Select(l => MapToListingDto(l)));
    }

    // 6. [ADMIN] Duyệt tin đăng (hỗ trợ duyệt trước cho tin hẹn giờ hoặc duyệt & công khai ngay)
    [HttpPut("{id}/approve")]
    [Authorize]
    public async Task<IActionResult> ApproveListing(int id, [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] ApproveListingRequest? req = null)
    {
        if (!IsAdminClaim())
            return Forbid();

        var listing = await _context.Listings.FindAsync(id);
        if (listing == null) return NotFound();

        var nowUtc = DateTime.UtcNow;
        listing.Status = ListingStatus.Approved;
        listing.IsVerified = true;
        listing.RejectReason = null;
        listing.UpdatedAt = nowUtc;

        // Nếu Admin chọn công khai ngay hoặc giờ hẹn đã qua: xóa hẹn giờ và tính lại thời hạn từ hiện tại
        if (listing.ScheduledAt.HasValue && (listing.ScheduledAt.Value <= nowUtc || req?.PublishNow == true))
        {
            listing.ScheduledAt = null;
            listing.ExpiresAt = listing.DisplayDays > 0 ? nowUtc.AddDays(listing.DisplayDays) : null;
            if ((listing.VipTier > 0 || (listing.IsVip ?? false)) && (!listing.PriorityTime.HasValue || listing.PriorityTime.Value < nowUtc))
            {
                listing.PriorityTime = nowUtc;
            }
        }
        else if (listing.ScheduledAt.HasValue && listing.DisplayDays > 0 && !listing.ExpiresAt.HasValue)
        {
            listing.ExpiresAt = listing.ScheduledAt.Value.AddDays(listing.DisplayDays);
        }
        else if (!listing.ScheduledAt.HasValue && listing.DisplayDays > 0 && !listing.ExpiresAt.HasValue)
        {
            listing.ExpiresAt = nowUtc.AddDays(listing.DisplayDays);
        }

        await _context.SaveChangesAsync();

        var isFutureScheduled = listing.ScheduledAt.HasValue && listing.ScheduledAt.Value > nowUtc;
        var msg = isFutureScheduled
            ? $"Đã kiểm duyệt trước thành công! Tin sẽ tự động đăng công khai lúc {listing.ScheduledAt!.Value.ToLocalTime():dd/MM/yyyy HH:mm}."
            : "Đã duyệt tin đăng thành công. Tin hiện đã được công khai!";

        return Ok(new { message = msg, isScheduled = isFutureScheduled, scheduledAt = listing.ScheduledAt, expiresAt = listing.ExpiresAt });
    }

    // 7. [ADMIN] Từ chối tin đăng kèm lý do (status = 'Rejected')
    [HttpPut("{id}/reject")]
    [Authorize]
    public async Task<IActionResult> RejectListing(int id, [FromBody] RejectRequest? req)
    {
        if (!IsAdminClaim())
            return Forbid();

        var listing = await _context.Listings.FindAsync(id);
        if (listing == null) return NotFound();

        if (string.IsNullOrWhiteSpace(req?.Reason))
            return BadRequest(new { message = "Vui lòng nhập lý do từ chối tin đăng!" });

        var reason = req.Reason.Trim();

        listing.Status = ListingStatus.Rejected;
        listing.RejectReason = reason;
        listing.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Đã từ chối tin đăng thành công. Lý do: '{reason}'" });
    }

    // 8. Đẩy tin lên đầu phân hạng (Bằng lượt đẩy còn lại HOẶC trừ 15.000đ từ Ví tài khoản)
    [HttpPut("{id}/push")]
    [Authorize]
    public async Task<IActionResult> PushListing(int id, [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] PushListingRequest? req = null)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var listing = await _context.Listings.FindAsync(id);
        if (listing == null) return NotFound();

        // CHẶN ĐẨY TIN ĐỐI VỚI TIN BỊ TỪ CHỐI, ĐÃ ĐÓNG, CHƯA DUYỆT HOẶC CHƯA TỚI GIỜ ĐĂNG
        if (listing.Status == ListingStatus.Rejected)
        {
            return BadRequest(new 
            { 
                code = "LISTING_REJECTED", 
                message = $"Không thể đẩy tin! Tin đăng này đã bị Ban quản trị từ chối kiểm duyệt (Lý do: {listing.RejectReason ?? "Nội dung chưa đạt tiêu chuẩn"}). Bạn không thể sử dụng gói đẩy tin cho tin đã bị từ chối." 
            });
        }

        if (listing.Status == ListingStatus.Sold || listing.Status == ListingStatus.Rented || listing.Status == ListingStatus.Closed)
        {
            return BadRequest(new
            {
                code = "LISTING_CLOSED",
                message = "Tin đăng này đã chốt giao dịch hoặc ngừng hiển thị. Không thể thực hiện đẩy tin!"
            });
        }

        if (listing.Status == ListingStatus.Pending)
        {
            return BadRequest(new 
            { 
                code = "LISTING_PENDING", 
                message = "Tin đăng đang trong trạng thái chờ Ban quản trị duyệt. Bạn chỉ có thể sử dụng tính năng đẩy tin sau khi tin đã được phê duyệt công khai!" 
            });
        }

        if (listing.ScheduledAt.HasValue && listing.ScheduledAt.Value > DateTime.UtcNow)
        {
            return BadRequest(new
            {
                code = "LISTING_SCHEDULED",
                message = "Tin đăng đang hẹn giờ công khai nên chưa xuất hiện trên trang tìm kiếm. Hãy bấm 'Đăng ngay' hoặc đợi tới giờ hiển thị rồi mới đẩy tin!"
            });
        }

        // Chỉ chủ tin hoặc Admin mới được đẩy tin
        bool isAdmin = IsAdminClaim();
        if (listing.OwnerId != userId.Value && !isAdmin)
            return Forbid();

        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null) return NotFound();

        isAdmin = isAdmin || user.Role.HasFlag(Role.Admin);
        const long retailPushFee = 15000;
        bool paidWithWallet = false;

        if (!isAdmin)
        {
            bool preferWallet = req?.UseWallet == true;
            if (!preferWallet && user.RemainingPushes > 0)
            {
                user.RemainingPushes -= 1;
            }
            else if (preferWallet && (user.WalletBalance + user.PromoBalance) >= retailPushFee)
            {
                long usePromo = Math.Min(user.PromoBalance, retailPushFee);
                long useMain = retailPushFee - usePromo;
                user.PromoBalance -= usePromo;
                user.WalletBalance -= useMain;
                paidWithWallet = true;

                _context.PackageTransactions.Add(new PackageTransaction
                {
                    TransactionCode = $"PSH-{DateTime.UtcNow:MMddHHmmss}-{listing.Id}",
                    UserId = user.Id,
                    UserName = user.FullName,
                    UserEmail = user.Email,
                    UserPhone = user.Phone,
                    PackageId = "push_retail_direct",
                    PackageName = $"Đẩy tin lẻ trực tiếp (#BDS-{listing.Id})",
                    AddedPushes = 0,
                    Amount = retailPushFee,
                    PaymentMethod = "WALLET",
                    Status = "Thành công",
                    IsRetail = true,
                    CreatedAt = DateTime.UtcNow
                });
            }
            else if (user.RemainingPushes <= 0)
            {
                return BadRequest(new
                {
                    code = "OUT_OF_PUSHES",
                    canPayWithWallet = (user.WalletBalance + user.PromoBalance) >= retailPushFee,
                    walletFee = retailPushFee,
                    totalBalance = user.WalletBalance + user.PromoBalance,
                    message = "Bạn đã sử dụng hết lượt đẩy tin. Có thể dùng 15.000 đ từ Số dư Ví hoặc mua thêm lượt đẩy!"
                });
            }
            else
            {
                return BadRequest(new
                {
                    code = "INSUFFICIENT_BALANCE",
                    message = $"Số dư ví không đủ {retailPushFee:N0} đ để đẩy tin lẻ. Vui lòng nạp thêm tiền vào ví!"
                });
            }
        }

        listing.PriorityTime = DateTime.UtcNow;
        listing.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var remainingText = isAdmin ? "vô hạn (Quyền Admin)" : $"{user.RemainingPushes} lượt";
        var payNote = paidWithWallet ? " (Đã trừ 15.000 đ từ Ví)" : "";
        return Ok(new
        {
            message = $"🚀 Đã đẩy tin lên đầu phân hạng thành công!{payNote} Lượt đẩy còn lại: {remainingText}",
            remainingPushes = user.RemainingPushes,
            walletBalance = user.WalletBalance,
            promoBalance = user.PromoBalance,
            totalBalance = user.WalletBalance + user.PromoBalance,
            priorityTime = listing.PriorityTime
        });
    }

    // 8.1 Cài đặt lịch Đẩy tin tự động theo khung giờ vàng (Hẹn giờ đẩy tin hằng ngày)
    [HttpPut("{id}/auto-push")]
    [Authorize]
    public async Task<IActionResult> ConfigureAutoPush(int id, [FromBody] ConfigureAutoPushRequest req)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var listing = await _context.Listings.FindAsync(id);
        if (listing == null) return NotFound(new { message = "Không tìm thấy tin đăng" });

        if (listing.OwnerId != userId.Value && !IsAdminClaim())
            return Forbid();

        if (!req.Enabled)
        {
            listing.AutoPushEnabled = false;
            listing.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return Ok(new { message = "Đã tắt chế độ đẩy tin tự động.", autoPushEnabled = false });
        }

        if (listing.Status == ListingStatus.Rejected || listing.Status == ListingStatus.Sold || listing.Status == ListingStatus.Rented || listing.Status == ListingStatus.Closed)
        {
            return BadRequest(new { message = "Tin đăng đã bị từ chối hoặc đã chốt giao dịch, không thể bật lịch đẩy tin tự động!" });
        }

        var validSlots = (req.Times ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s =>
            {
                if (TimeSpan.TryParseExact(s, new[] { @"hh\:mm", @"h\:mm" }, null, out var ts) && ts >= TimeSpan.Zero && ts < TimeSpan.FromHours(24))
                    return $"{ts.Hours:00}:{ts.Minutes:00}";
                return null;
            })
            .Where(s => s != null)
            .Select(s => s!)
            .Distinct()
            .OrderBy(s => s)
            .Take(6)
            .ToList();

        if (validSlots.Count == 0)
            return BadRequest(new { message = "Vui lòng chọn ít nhất 1 khung giờ đẩy hợp lệ (định dạng HH:mm, VD: 08:30, 19:30)." });

        listing.AutoPushEnabled = true;
        listing.AutoPushTimes = string.Join(",", validSlots);
        listing.AutoPushPerDay = Math.Clamp(req.PerDay > 0 ? req.PerDay : validSlots.Count, 1, 6);
        listing.AutoPushUseWallet = req.UseWallet;
        listing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(new
        {
            message = $"Đã bật đẩy tin tự động lúc {listing.AutoPushTimes} (tối đa {listing.AutoPushPerDay} lần/ngày).",
            autoPushEnabled = listing.AutoPushEnabled,
            autoPushTimes = listing.AutoPushTimes,
            autoPushPerDay = listing.AutoPushPerDay,
            autoPushUseWallet = listing.AutoPushUseWallet
        });
    }

    // 8.2 Nâng cấp Gói màu hiển thị (Gói Xanh=1 / Gói Vàng=2 / Gói Đỏ=3) theo số ngày (7, 15, 30 ngày) & đưa lên đầu phân hạng
    [HttpPut("{id}/upgrade-tier")]
    [Authorize]
    public async Task<IActionResult> UpgradeListingTier(int id, [FromBody] UpgradeTierRequest req)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var listing = await _context.Listings.FindAsync(id);
        if (listing == null) return NotFound(new { message = "Không tìm thấy tin đăng" });

        if (listing.OwnerId != userId.Value && !IsAdminClaim())
            return Forbid();

        if (listing.Status == ListingStatus.Rejected || listing.Status == ListingStatus.Sold || listing.Status == ListingStatus.Rented || listing.Status == ListingStatus.Closed)
            return BadRequest(new { message = "Tin đăng đã bị từ chối hoặc đã chốt giao dịch, không thể nâng cấp gói." });

        int tier = Math.Clamp(req.VipTier, 1, 3);
        int currentTier = ResolveVipRank(listing);
        if (tier < currentTier)
        {
            string currentLabel = currentTier >= 3 ? "VIP Kim Cương" : (currentTier == 2 ? "VIP Vàng" : "VIP Bạc");
            return BadRequest(new { message = $"Tin đăng hiện đang ở hạng cao hơn ({currentLabel}), không thể hạ xuống hạng thấp hơn. Hãy chọn cùng hạng để gia hạn/đẩy hoặc nâng lên hạng cao hơn." });
        }
        int days = req.Days == 30 ? 30 : (req.Days == 15 ? 15 : 7);

        int pushCost = (tier, days) switch
        {
            (1, 7) => 1, (1, 15) => 2, (1, 30) => 3,
            (2, 7) => 2, (2, 15) => 3, (2, 30) => 5,
            (3, 7) => 3, (3, 15) => 5, _ => 8
        };
        long walletFee = (tier, days) switch
        {
            (1, 7) => 15000, (1, 15) => 25000, (1, 30) => 45000,
            (2, 7) => 30000, (2, 15) => 50000, (2, 30) => 90000,
            (3, 7) => 50000, (3, 15) => 85000, _ => 150000
        };
        string tierLabel = tier == 3 ? "Gói Đỏ (Kim Cương)" : (tier == 2 ? "Gói Vàng" : "Gói Xanh (Bạc)");

        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null) return NotFound();

        bool isAdmin = IsAdminClaim() || user.Role.HasFlag(Role.Admin);
        if (!isAdmin)
        {
            if (req.UseWallet)
            {
                if ((user.WalletBalance + user.PromoBalance) < walletFee)
                {
                    return BadRequest(new
                    {
                        code = "INSUFFICIENT_BALANCE",
                        message = $"Số dư ví không đủ {walletFee:N0} đ để nâng cấp {tierLabel} ({days} ngày)."
                    });
                }
                long usePromo = Math.Min(user.PromoBalance, walletFee);
                user.PromoBalance -= usePromo;
                user.WalletBalance -= (walletFee - usePromo);

                _context.PackageTransactions.Add(new PackageTransaction
                {
                    TransactionCode = $"UPG-{DateTime.UtcNow:MMddHHmmss}-{listing.Id}",
                    UserId = user.Id,
                    UserName = user.FullName,
                    UserEmail = user.Email,
                    UserPhone = user.Phone,
                    PackageId = $"upgrade_tier_{tier}_{days}d",
                    PackageName = $"Nâng cấp {tierLabel} - {days} ngày (#BDS-{listing.Id})",
                    AddedPushes = 0,
                    Amount = walletFee,
                    PaymentMethod = "WALLET",
                    Status = "Thành công",
                    IsRetail = true,
                    CreatedAt = DateTime.UtcNow
                });
            }
            else if (user.RemainingPushes < pushCost)
            {
                return BadRequest(new
                {
                    code = "OUT_OF_PUSHES",
                    canPayWithWallet = (user.WalletBalance + user.PromoBalance) >= walletFee,
                    walletFee,
                    pushCost,
                    message = $"Cần {pushCost} lượt đẩy để nâng cấp {tierLabel} ({days} ngày), bạn còn {user.RemainingPushes} lượt. Bạn có thể thanh toán {walletFee:N0} đ từ Số dư Ví!"
                });
            }
            else
            {
                user.RemainingPushes -= pushCost;
            }
        }

        var nowUtc = DateTime.UtcNow;
        listing.VipTier = tier;
        listing.IsVip = true;
        listing.PriorityTime = nowUtc;
        listing.UpdatedAt = nowUtc;

        if (listing.DisplayDays > 0)
        {
            var baseStart = listing.ScheduledAt.HasValue && listing.ScheduledAt.Value > nowUtc ? listing.ScheduledAt.Value : nowUtc;
            var newExp = baseStart.AddDays(days);
            if (!listing.ExpiresAt.HasValue || listing.ExpiresAt.Value < newExp)
            {
                listing.ExpiresAt = newExp;
            }
            if (listing.DisplayDays < days)
            {
                listing.DisplayDays = days;
            }
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = $"🎨 Đã nâng cấp lên {tierLabel} ({days} ngày) và đưa tin lên đầu phân hạng thành công!",
            vipTier = listing.VipTier,
            expiresAt = listing.ExpiresAt,
            pushedAt = listing.PriorityTime,
            remainingPushes = user.RemainingPushes,
            walletBalance = user.WalletBalance,
            promoBalance = user.PromoBalance,
            totalBalance = user.WalletBalance + user.PromoBalance
        });
    }

    // 9. Cập nhật trạng thái BĐS (Đã bán, Đã cho thuê, Ẩn tin)
    [HttpPut("{id}/status")]
    [Authorize]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusRequest req)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var listing = await _context.Listings.FindAsync(id);
        if (listing == null) return NotFound();

        if (listing.OwnerId != userId.Value && !IsAdminClaim())
            return Forbid();

        if (Enum.TryParse<ListingStatus>(req.Status, true, out var newStatus))
        {
            listing.Status = newStatus;
            listing.UpdatedAt = DateTime.UtcNow;

            int closedRentCount = 0;
            // ĐỒNG BỘ TRẠNG THÁI TỰ ĐỘNG KHI CHỐT GIAO DỊCH:
            // Khi tin 'Sale' chuyển sang 'Sold' (Đã bán): Tự động tìm tất cả tin 'Rent' có cùng PropertyFingerprint
            // hoặc cùng địa chỉ BĐS đang ở trạng thái 'Approved' hoặc 'Pending' và chuyển sang 'Closed' (Ngừng giao dịch do BĐS đã bán).
            if (listing.Type == PropertyType.Sale && newStatus == ListingStatus.Sold)
            {
                var fp = listing.PropertyFingerprint;
                if (string.IsNullOrWhiteSpace(fp))
                {
                    fp = PropertyFingerprintHelper.GenerateFingerprint(listing.City, listing.District, listing.Address, listing.Area, listing.Bedrooms);
                    listing.PropertyFingerprint = fp;
                }

                var cleanAddr = PropertyFingerprintHelper.CleanString(listing.Address ?? "");
                var cleanDist = PropertyFingerprintHelper.CleanString(listing.District ?? "");
                var cleanCity = PropertyFingerprintHelper.CleanString(listing.City ?? "");

                // Tìm tất cả các tin Cho thuê khác của cùng thực thể BĐS
                var candidateRents = await _context.Listings
                    .Where(l => l.Id != listing.Id 
                             && l.Type == PropertyType.Rent 
                             && (l.Status == ListingStatus.Approved || l.Status == ListingStatus.Pending))
                    .ToListAsync();

                var matchingRents = candidateRents.Where(l => 
                {
                    if (!string.IsNullOrWhiteSpace(fp) && !string.IsNullOrWhiteSpace(l.PropertyFingerprint) && l.PropertyFingerprint == fp)
                        return true;
                    var cAddr = PropertyFingerprintHelper.CleanString(l.Address ?? "");
                    var cDist = PropertyFingerprintHelper.CleanString(l.District ?? "");
                    var cCity = PropertyFingerprintHelper.CleanString(l.City ?? "");
                    return !string.IsNullOrWhiteSpace(cleanAddr) && cAddr == cleanAddr && cDist == cleanDist && cCity == cleanCity;
                }).ToList();

                foreach (var rentListing in matchingRents)
                {
                    rentListing.Status = ListingStatus.Closed;
                    rentListing.RejectReason = $"Hệ thống tự động đóng tin cho thuê (Closed) do bất động sản đã chốt bán thành công theo tin #{listing.Id}.";
                    rentListing.UpdatedAt = DateTime.UtcNow;
                    if (string.IsNullOrWhiteSpace(rentListing.PropertyFingerprint) && !string.IsNullOrWhiteSpace(fp))
                    {
                        rentListing.PropertyFingerprint = fp;
                    }
                }
                closedRentCount = matchingRents.Count;
            }
            // Ngược lại, nếu tin 'Rent' chuyển sang 'Rented' (Đã cho thuê), tin 'Sale' cùng PropertyFingerprint
            // vẫn giữ nguyên trạng thái hoạt động (vì thực tế nhà đang có hợp đồng thuê vẫn có thể bán kèm dòng tiền).

            await _context.SaveChangesAsync();

            var statusVietnamese = newStatus switch
            {
                ListingStatus.Sold => "Đã bán",
                ListingStatus.Rented => "Đã cho thuê",
                ListingStatus.Closed => "Đã ngừng giao dịch",
                ListingStatus.Approved => "Đang hiển thị",
                ListingStatus.Pending => "Chờ duyệt",
                ListingStatus.Rejected => "Bị từ chối",
                _ => newStatus.ToString()
            };

            var msg = $"Đã cập nhật trạng thái tin thành: {statusVietnamese}";
            if (closedRentCount > 0)
            {
                msg += $". Hệ thống đã tự động đóng {closedRentCount} tin cho thuê liên quan của bất động sản này do BĐS đã bán.";
            }

            return Ok(new 
            { 
                message = msg,
                status = newStatus.ToString(),
                closedRentCount = closedRentCount 
            });
        }

        return BadRequest(new { message = "Trạng thái không hợp lệ" });
    }

    // 10. Tạo tin đăng BĐS mới
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] CreateListingRequest request)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue)
            return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ" });

        // Kiểm tra quyền từ Database trước khi validate dữ liệu: Admin, Người mua (Buyer) và Người thuê (Tenant) không được đăng tin
        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null)
            return Unauthorized(new { message = "Không tìm thấy thông tin tài khoản người dùng" });

        if (user.Role.HasFlag(Role.Admin))
        {
            return StatusCode(403, new
            {
                message = "Tài khoản Quản trị viên (Admin) chỉ thực hiện nhiệm vụ quản trị hệ thống và kiểm duyệt tin, không tham gia đăng tin bất động sản."
            });
        }

        bool isAgent = user.Role.HasFlag(Role.Agent) || user.Role.HasFlag(Role.Broker);
        bool isSeller = user.Role.HasFlag(Role.Seller);
        bool isLandlord = user.Role.HasFlag(Role.Landlord);
        bool canPost = isSeller || isLandlord || isAgent;
        if (!canPost)
        {
            return StatusCode(403, new
            {
                message = "Tài khoản của bạn chưa có quyền đăng tin. Vui lòng vào Hồ sơ cá nhân chọn vai trò Người bán, Cho thuê hoặc Môi giới để đăng tin bất động sản!"
            });
        }

        // BẮT BUỘC ĐÃ HOÀN TẤT XÁC MINH DANH TÍNH (KYC) ĐỐI VỚI VAI TRÒ ĐĂNG TIN
        if (!user.IsVerified && user.KycStatus != "Approved")
        {
            return StatusCode(403, new
            {
                code = "KYC_REQUIRED",
                message = "Tài khoản chưa hoàn tất xác minh danh tính (KYC). Vui lòng gửi hồ sơ xác thực CCCD & SĐT để Ban quản trị phê duyệt trước khi tạo tin đăng mới!"
            });
        }

        // Hỗ trợ nhận ảnh từ mảng images hoặc chuỗi imageUrls
        if (string.IsNullOrWhiteSpace(request.ImageUrls) && request.Images.HasValue)
        {
            if (request.Images.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                var urls = request.Images.Value.EnumerateArray()
                    .Select(x => x.GetString())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .ToList();
                if (urls.Count > 0)
                    request.ImageUrls = string.Join(",", urls);
            }
            else if (request.Images.Value.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                request.ImageUrls = request.Images.Value.GetString();
            }
        }

        // 1. Kiểm tra Tiêu đề (bắt buộc từ 10 đến 200 ký tự)
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length < 10 || request.Title.Trim().Length > 200)
            return BadRequest(new { message = "Tiêu đề tin đăng bắt buộc phải từ 10 đến 200 ký tự." });

        // 2. Kiểm tra Loại giao dịch
        if (!Enum.TryParse<PropertyType>(request.Type, true, out var pType))
            return BadRequest(new { message = "Loại giao dịch không hợp lệ (Bắt buộc là Sale hoặc Rent)." });

        // 3. Kiểm tra Tỉnh/Thành phố & Quận/Huyện
        if (string.IsNullOrWhiteSpace(request.City))
            return BadRequest(new { message = "Vui lòng chọn Tỉnh / Thành phố." });
        if (string.IsNullOrWhiteSpace(request.District))
            return BadRequest(new { message = "Vui lòng chọn Quận / Huyện." });

        // 4. Kiểm tra Địa chỉ chi tiết (số nhà, tên đường/dự án — bắt buộc để tạo PropertyFingerprint)
        if (string.IsNullOrWhiteSpace(request.Address))
            return BadRequest(new { message = "Vui lòng nhập Địa chỉ chi tiết (số nhà, tên đường/khu phố/dự án) để định danh chính xác bất động sản." });

        // 5. Kiểm tra Mức giá (số nguyên >= 1.000.000 VNĐ)
        if (request.Price < 1000000 || request.Price % 1 != 0)
            return BadRequest(new { message = "Mức giá phải là số nguyên tối thiểu từ 1.000.000 VNĐ trở lên." });

        // 6. Kiểm tra Diện tích (số > 0 m²)
        if (request.Area <= 0)
            return BadRequest(new { message = "Diện tích bất động sản bắt buộc phải lớn hơn 0 m²." });

        // 7. Kiểm tra Mô tả chi tiết (tối thiểu 30 ký tự)
        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length < 30)
            return BadRequest(new { message = "Nội dung mô tả chi tiết bắt buộc phải có tối thiểu 30 ký tự để cung cấp đủ thông tin cho người xem." });

        // 8. BẮT BUỘC PHẢI CÓ ÍT NHẤT 1 HÌNH ẢNH THỰC TẾ
        if (string.IsNullOrWhiteSpace(request.ImageUrls))
            return BadRequest(new { message = "Vui lòng tải lên ít nhất 1 hình ảnh thực tế của bất động sản. Tin đăng bắt buộc phải có ảnh!" });

        // PHÂN QUYỀN THEO ROLE CHO LOẠI GIAO DỊCH (TYPE):
        // - Seller: chỉ đăng được tin Bán (Sale)
        // - Landlord: chỉ đăng được tin Cho thuê (Rent)
        // - Agent / Broker / composite roles: đăng được cả 2
        if (!isAgent)
        {
            if (pType == PropertyType.Sale && !isSeller)
            {
                return StatusCode(403, new { 
                    message = "Tài khoản của bạn chỉ có quyền Cho thuê (Landlord). Để đăng tin Bán, vui lòng vào Hồ sơ đăng ký thêm vai trò Người bán hoặc Môi giới!" 
                });
            }
            if (pType == PropertyType.Rent && !isLandlord)
            {
                return StatusCode(403, new { 
                    message = "Tài khoản của bạn chỉ có quyền Người bán (Seller). Để đăng tin Cho thuê, vui lòng vào Hồ sơ đăng ký thêm vai trò Cho thuê hoặc Môi giới!" 
                });
            }
        }

        // Sinh mã PropertyFingerprint định danh thực thể BĐS (dùng chung cho cả Bán và Thuê)
        var fingerprint = PropertyFingerprintHelper.GenerateFingerprint(
            request.City, 
            request.District, 
            request.Address, 
            request.Area, 
            request.Bedrooms);

        // Quy tắc kiểm tra trùng lặp: Cho phép 1 tài khoản có tối đa 2 tin đang hoạt động cho cùng 1 BĐS:
        // 1 tin Type = 'Sale' và 1 tin Type = 'Rent'.
        // Chặn trùng lặp nếu tài khoản đã có tin cùng loại (Type) đang hoạt động (Approved hoặc Pending).
        var duplicateOwnListing = await _context.Listings.FirstOrDefaultAsync(l => 
            l.OwnerId == userId.Value 
            && l.PropertyFingerprint == fingerprint 
            && l.Type == pType
            && (l.Status == ListingStatus.Approved || l.Status == ListingStatus.Pending));

        if (duplicateOwnListing != null)
        {
            var typeLabel = pType == PropertyType.Sale ? "Bán" : "Cho thuê";
            return BadRequest(new { 
                message = $"Bạn đã có một tin đăng {typeLabel} đang hoạt động cho bất động sản này. Vui lòng cập nhật hoặc đẩy tin cũ thay vì đăng trùng." 
            });
        }

        var role = user.Role.ToString();

        // Tin đăng của Seller/Landlord/Agent tạo ra ở trạng thái Chờ duyệt (Pending)
        // Nếu là Admin thì duyệt luôn (Approved)
        var initialStatus = (role == "Admin") ? ListingStatus.Approved : ListingStatus.Pending;

        var desc = request.Description?.Trim() ?? "";
        var extraDetails = new List<string>();
        if (!string.IsNullOrWhiteSpace(request.Category)) extraDetails.Add($"Loại BĐS: {request.Category.Trim()}");
        if (!string.IsNullOrWhiteSpace(request.Legal)) extraDetails.Add($"Pháp lý: {request.Legal.Trim()}");
        if (!string.IsNullOrWhiteSpace(request.Furniture)) extraDetails.Add($"Nội thất: {request.Furniture.Trim()}");
        if (!string.IsNullOrWhiteSpace(request.Project)) extraDetails.Add($"Dự án: {request.Project.Trim()}");

        if (extraDetails.Count > 0 && !desc.Contains("Loại BĐS:"))
        {
            desc = desc + (string.IsNullOrWhiteSpace(desc) ? "" : "\n\n") + "[Thông tin chi tiết]: " + string.Join(" • ", extraDetails);
        }

        int vipTier = Math.Clamp(request.VipTier ?? ((request.IsVip ?? false) ? 2 : 0), 0, 3);
        bool isVipRequested = vipTier > 0;
        DateTime? priorityTime = null;

        if (isVipRequested)
        {
            int pushCost = vipTier;
            long walletFee = vipTier == 3 ? 50000 : (vipTier == 2 ? 30000 : 15000);
            if (role != "Admin")
            {
                if (request.UseWalletForVip == true)
                {
                    if ((user.WalletBalance + user.PromoBalance) < walletFee)
                        return BadRequest(new { code = "INSUFFICIENT_BALANCE", message = $"Số dư ví không đủ {walletFee:N0} đ để đăng gói VIP này." });
                    long usePromo = Math.Min(user.PromoBalance, walletFee);
                    user.PromoBalance -= usePromo;
                    user.WalletBalance -= (walletFee - usePromo);
                    _context.PackageTransactions.Add(new PackageTransaction
                    {
                        TransactionCode = $"VIP-{DateTime.UtcNow:MMddHHmmss}-{user.Id}",
                        UserId = user.Id,
                        UserName = user.FullName,
                        UserEmail = user.Email,
                        UserPhone = user.Phone,
                        PackageId = $"vip_tier_{vipTier}",
                        PackageName = vipTier == 3 ? "Nâng hạng VIP Kim Cương" : (vipTier == 2 ? "Nâng hạng VIP Vàng" : "Nâng hạng VIP Bạc"),
                        AddedPushes = 0,
                        Amount = walletFee,
                        PaymentMethod = "WALLET",
                        Status = "Thành công",
                        IsRetail = true,
                        CreatedAt = DateTime.UtcNow
                    });
                }
                else if (user.RemainingPushes < pushCost)
                {
                    return BadRequest(new
                    {
                        code = "OUT_OF_PUSHES",
                        message = $"Gói VIP này cần {pushCost} lượt đẩy (hoặc thanh toán {walletFee:N0} đ từ Số dư Ví). Bạn hiện còn {user.RemainingPushes} lượt đẩy!"
                    });
                }
                else
                {
                    user.RemainingPushes -= pushCost;
                }
            }
            priorityTime = DateTime.UtcNow;
        }

        DateTime? scheduledAtUtc = null;
        if (request.ScheduledAt.HasValue)
        {
            var schedUtc = request.ScheduledAt.Value.Kind == DateTimeKind.Utc
                ? request.ScheduledAt.Value
                : request.ScheduledAt.Value.ToUniversalTime();
            if (schedUtc <= DateTime.UtcNow.AddMinutes(-2))
                return BadRequest(new { message = "Thời gian hẹn giờ đăng tin phải từ thời điểm hiện tại trở đi." });
            scheduledAtUtc = schedUtc;
        }

        int displayDays = request.DisplayDays <= 0 ? 0 : Math.Clamp(request.DisplayDays, 1, 3650);
        DateTime? expiresAtUtc = null;
        if (request.CustomExpiresAt.HasValue)
        {
            var expUtc = request.CustomExpiresAt.Value.Kind == DateTimeKind.Utc
                ? request.CustomExpiresAt.Value
                : request.CustomExpiresAt.Value.ToUniversalTime();
            var refStart = scheduledAtUtc ?? DateTime.UtcNow;
            if (expUtc <= refStart.AddMinutes(1))
                return BadRequest(new { message = "Thời gian kết thúc (gỡ tin) phải lớn hơn thời điểm bắt đầu hiển thị." });
            expiresAtUtc = expUtc;
            displayDays = Math.Max(1, (int)Math.Ceiling((expUtc - refStart).TotalDays));
        }
        else if (displayDays > 0)
        {
            expiresAtUtc = (scheduledAtUtc ?? DateTime.UtcNow).AddDays(displayDays);
        }

        var listing = new Listing
        {
            Title = request.Title.Trim(),
            Description = desc,
            Type = pType,
            Price = request.Price > 0 ? request.Price : 0,
            Address = request.Address?.Trim() ?? "",
            City = request.City?.Trim() ?? "",
            District = request.District?.Trim() ?? "",
            Direction = request.Direction?.Trim() ?? "",
            Area = request.Area > 0 ? request.Area : 0,
            Bedrooms = request.Bedrooms > 0 ? request.Bedrooms : 0,
            Bathrooms = request.Bathrooms > 0 ? request.Bathrooms : 0,
            ImageUrls = request.ImageUrls ?? "",
            Status = initialStatus,
            ViewCount = 0,
            IsVip = isVipRequested,
            VipTier = vipTier,
            PriorityTime = priorityTime,
            ScheduledAt = scheduledAtUtc,
            DisplayDays = displayDays,
            ExpiresAt = expiresAtUtc,
            IsVerified = false,
            PropertyFingerprint = fingerprint,
            OwnerId = userId.Value,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Listings.Add(listing);
        await _context.SaveChangesAsync();

        var msg = scheduledAtUtc.HasValue
            ? $"Tin đăng đã lưu và hẹn giờ hiển thị vào {scheduledAtUtc.Value.ToLocalTime():dd/MM/yyyy HH:mm} (sau khi Ban quản trị duyệt)!"
            : "Tin đăng đã gửi và đang chờ duyệt! Ban quản trị sẽ kiểm duyệt tin trước khi hiển thị.";

        return Ok(new { id = listing.Id, status = initialStatus.ToString(), scheduledAt = scheduledAtUtc, displayDays, expiresAt = expiresAtUtc, message = msg });
    }

    // 10.1 Cập nhật / Chỉnh sửa tin đăng BĐS (CHỈ DÀNH RIÊNG CHO NGƯỜI ĐĂNG TIN ĐÓ)
    [HttpPut("{id}")]
    [Authorize]
    public async Task<IActionResult> Update(int id, [FromBody] CreateListingRequest request)
    {
        // 1. Kiểm tra Tiêu đề (bắt buộc từ 10 đến 200 ký tự)
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length < 10 || request.Title.Trim().Length > 200)
            return BadRequest(new { message = "Tiêu đề tin đăng bắt buộc phải từ 10 đến 200 ký tự." });

        // 2. Kiểm tra Loại giao dịch
        if (!Enum.TryParse<PropertyType>(request.Type, true, out var pType))
            return BadRequest(new { message = "Loại giao dịch không hợp lệ (Bắt buộc là Sale hoặc Rent)." });

        // 3. Kiểm tra Tỉnh/Thành phố & Quận/Huyện
        if (string.IsNullOrWhiteSpace(request.City))
            return BadRequest(new { message = "Vui lòng chọn Tỉnh / Thành phố." });
        if (string.IsNullOrWhiteSpace(request.District))
            return BadRequest(new { message = "Vui lòng chọn Quận / Huyện." });

        // 4. Kiểm tra Địa chỉ chi tiết (số nhà, tên đường/dự án)
        if (string.IsNullOrWhiteSpace(request.Address))
            return BadRequest(new { message = "Vui lòng nhập Địa chỉ chi tiết (số nhà, tên đường/khu phố/dự án) để định danh chính xác bất động sản." });

        // 5. Kiểm tra Mức giá (số nguyên >= 1.000.000 VNĐ)
        if (request.Price < 1000000 || request.Price % 1 != 0)
            return BadRequest(new { message = "Mức giá phải là số nguyên tối thiểu từ 1.000.000 VNĐ trở lên." });

        // 6. Kiểm tra Diện tích (số > 0 m²)
        if (request.Area <= 0)
            return BadRequest(new { message = "Diện tích bất động sản bắt buộc phải lớn hơn 0 m²." });

        // 7. Kiểm tra Mô tả chi tiết (tối thiểu 30 ký tự)
        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length < 30)
            return BadRequest(new { message = "Nội dung mô tả chi tiết bắt buộc phải có tối thiểu 30 ký tự để cung cấp đủ thông tin cho người xem." });

        // 8. BẮT BUỘC PHẢI CÓ ÍT NHẤT 1 HÌNH ẢNH THỰC TẾ
        if (string.IsNullOrWhiteSpace(request.ImageUrls))
            return BadRequest(new { message = "Vui lòng tải lên ít nhất 1 hình ảnh thực tế của bất động sản. Tin đăng bắt buộc phải có ảnh!" });

        var userId = GetCurrentUserId();
        if (!userId.HasValue)
            return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ" });

        var listing = await _context.Listings.FindAsync(id);
        if (listing == null)
            return NotFound(new { message = "Không tìm thấy tin đăng" });

        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null)
            return Unauthorized(new { message = "Không tìm thấy thông tin tài khoản người dùng" });

        // CHỈ NGƯỜI ĐĂNG TIN (CHỦ SỞ HỮU TIN ĐĂNG) MỚI ĐƯỢC PHÉP CHỈNH SỬA
        // Quản trị viên (Admin) chỉ thực hiện nhiệm vụ kiểm duyệt (duyệt/từ chối) hoặc xóa tin vi phạm, không được sửa tin của người khác.
        if (listing.OwnerId != userId.Value)
        {
            return StatusCode(403, new { 
                message = "Chỉ người đăng tin mới có quyền chỉnh sửa tin đăng này. Quản trị viên chỉ thực hiện kiểm duyệt hoặc xóa tin vi phạm." 
            });
        }

        bool isAgent = user.Role.HasFlag(Role.Agent);
        bool isSeller = user.Role.HasFlag(Role.Seller);
        bool isLandlord = user.Role.HasFlag(Role.Landlord);

        if (!isAgent)
        {
            if (pType == PropertyType.Sale && !isSeller)
            {
                return StatusCode(403, new { 
                    message = "Tài khoản của bạn chỉ có quyền Cho thuê (Landlord). Không thể chuyển tin sang Bán!" 
                });
            }
            if (pType == PropertyType.Rent && !isLandlord)
            {
                return StatusCode(403, new { 
                    message = "Tài khoản của bạn chỉ có quyền Người bán (Seller). Không thể chuyển tin sang Cho thuê!" 
                });
            }
        }

        // Sinh mã PropertyFingerprint định danh thực thể BĐS
        // Sinh mã PropertyFingerprint định danh thực thể BĐS (dùng chung cho cả Bán và Thuê)
        var fingerprint = PropertyFingerprintHelper.GenerateFingerprint(
            request.City, 
            request.District, 
            request.Address, 
            request.Area, 
            request.Bedrooms);

        // Chống spam cùng 1 tài khoản (OwnerId) và cùng loại (Type) - trừ chính tin hiện tại
        var duplicateOwnListing = await _context.Listings.FirstOrDefaultAsync(l => 
            l.Id != id
            && l.OwnerId == userId.Value 
            && l.PropertyFingerprint == fingerprint 
            && l.Type == pType
            && (l.Status == ListingStatus.Approved || l.Status == ListingStatus.Pending));

        if (duplicateOwnListing != null)
        {
            var typeLabel = pType == PropertyType.Sale ? "Bán" : "Cho thuê";
            return BadRequest(new { 
                message = $"Bạn đã có một tin đăng {typeLabel} đang hoạt động cho bất động sản này. Vui lòng cập nhật hoặc đẩy tin cũ thay vì đăng trùng." 
            });
        }

        listing.Title = request.Title.Trim();
        listing.Type = pType;
        listing.PropertyFingerprint = fingerprint;
        listing.Price = request.Price > 0 ? request.Price : 0;
        listing.Area = request.Area > 0 ? request.Area : 0;
        listing.Bedrooms = request.Bedrooms > 0 ? request.Bedrooms : 0;
        listing.Bathrooms = request.Bathrooms > 0 ? request.Bathrooms : 0;
        listing.Address = request.Address?.Trim() ?? "";
        listing.City = request.City?.Trim() ?? "";
        listing.District = request.District?.Trim() ?? "";
        listing.Direction = request.Direction?.Trim() ?? "";

        if (request.ImageUrls != null)
        {
            listing.ImageUrls = request.ImageUrls;
        }

        var desc = request.Description?.Trim() ?? "";
        var extraDetails = new List<string>();
        if (!string.IsNullOrWhiteSpace(request.Category)) extraDetails.Add($"Loại BĐS: {request.Category.Trim()}");
        if (!string.IsNullOrWhiteSpace(request.Legal)) extraDetails.Add($"Pháp lý: {request.Legal.Trim()}");
        if (!string.IsNullOrWhiteSpace(request.Furniture)) extraDetails.Add($"Nội thất: {request.Furniture.Trim()}");
        if (!string.IsNullOrWhiteSpace(request.Project)) extraDetails.Add($"Dự án: {request.Project.Trim()}");

        if (extraDetails.Count > 0 && !desc.Contains("Loại BĐS:"))
        {
            desc = desc + (string.IsNullOrWhiteSpace(desc) ? "" : "\n\n") + "[Thông tin chi tiết]: " + string.Join(" • ", extraDetails);
        }
        listing.Description = desc;

        DateTime? scheduledAtUtc = listing.ScheduledAt;
        if (request.ScheduledAt.HasValue)
        {
            scheduledAtUtc = request.ScheduledAt.Value.Kind == DateTimeKind.Utc
                ? request.ScheduledAt.Value
                : request.ScheduledAt.Value.ToUniversalTime();
            listing.ScheduledAt = scheduledAtUtc;
        }
        else if (request.ClearSchedule == true)
        {
            scheduledAtUtc = null;
            listing.ScheduledAt = null;
        }

        if (request.CustomExpiresAt.HasValue)
        {
            var expUtc = request.CustomExpiresAt.Value.Kind == DateTimeKind.Utc
                ? request.CustomExpiresAt.Value
                : request.CustomExpiresAt.Value.ToUniversalTime();
            var refStart = scheduledAtUtc ?? DateTime.UtcNow;
            if (expUtc <= refStart.AddMinutes(1))
                return BadRequest(new { message = "Thời gian kết thúc (gỡ tin) phải lớn hơn thời điểm bắt đầu hiển thị." });
            listing.ExpiresAt = expUtc;
            listing.DisplayDays = Math.Max(1, (int)Math.Ceiling((expUtc - refStart).TotalDays));
        }
        else if (request.DisplayDays <= 0)
        {
            listing.DisplayDays = 0;
            listing.ExpiresAt = null; // Vĩnh viễn
        }
        else
        {
            listing.DisplayDays = Math.Clamp(request.DisplayDays, 1, 3650);
            listing.ExpiresAt = (scheduledAtUtc ?? DateTime.UtcNow).AddDays(listing.DisplayDays);
        }

        // Nếu người dùng chỉnh sửa nội dung/giá/địa chỉ của tin (dù đang Approved hay Rejected),
        // tự động chuyển trạng thái về Chờ duyệt (Pending) để Ban quản trị kiểm duyệt lại trước khi tiếp tục hiển thị ngoài trang chủ.
        if (listing.Status == ListingStatus.Approved || listing.Status == ListingStatus.Rejected)
        {
            listing.Status = ListingStatus.Pending;
            listing.RejectReason = null;
        }

        listing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var successMsg = (listing.Status == ListingStatus.Pending)
            ? "Đã lưu chỉnh sửa thành công! Tin đăng đã được gửi lại vào danh sách Chờ duyệt của Ban quản trị."
            : "Đã cập nhật thông tin tin đăng bất động sản thành công!";

        return Ok(new { 
            id = listing.Id, 
            status = listing.Status.ToString(),
            scheduledAt = listing.ScheduledAt,
            displayDays = listing.DisplayDays,
            expiresAt = listing.ExpiresAt,
            message = successMsg 
        });
    }

    // 10.2 Hủy hẹn giờ để công khai tin ngay lập tức
    [HttpPut("{id}/publish-now")]
    [Authorize]
    public async Task<IActionResult> PublishNow(int id)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var listing = await _context.Listings.FindAsync(id);
        if (listing == null) return NotFound(new { message = "Không tìm thấy tin đăng" });

        if (listing.OwnerId != userId.Value && !IsAdminClaim())
            return Forbid();

        listing.ScheduledAt = null;
        listing.ExpiresAt = listing.DisplayDays > 0 ? DateTime.UtcNow.AddDays(listing.DisplayDays) : null;
        listing.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = listing.Status == ListingStatus.Approved
                ? "Đã hủy hẹn giờ! Tin đăng đã được hiển thị công khai ngay lập tức."
                : "Đã hủy hẹn giờ! Tin đăng sẽ tự động công khai ngay khi Ban quản trị phê duyệt.",
            expiresAt = listing.ExpiresAt
        });
    }

    // 11. Xóa tin đăng (BẮT BUỘC kèm lý do xóa tin)
    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> Delete(
        int id,
        [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] DeleteListingRequest? req = null,
        [FromQuery] string? reason = null)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var listing = await _context.Listings.FindAsync(id);
        if (listing == null) return NotFound(new { message = "Không tìm thấy tin đăng cần xóa" });

        bool isAdmin = IsAdminClaim();
        if (listing.OwnerId != userId.Value && !isAdmin)
            return Forbid();

        var deleteReason = (req?.Reason ?? reason ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(deleteReason))
        {
            return BadRequest(new { message = "Vui lòng nhập lý do xóa tin đăng trước khi xác nhận!" });
        }

        var listingTitle = listing.Title;

        var leads = await _context.Leads.Where(ld => ld.ListingId == id).ToListAsync();
        if (leads.Count > 0) _context.Leads.RemoveRange(leads);

        var reports = await _context.Reports.Where(r => r.ListingId == id).ToListAsync();
        if (reports.Count > 0) _context.Reports.RemoveRange(reports);

        _context.Listings.Remove(listing);
        await _context.SaveChangesAsync();

        Console.WriteLine($">>> [DELETE LISTING] #{id} ('{listingTitle}') bởi User #{userId} (Admin={isAdmin}) | Lý do: {deleteReason}");
        return Ok(new
        {
            message = $"Đã xóa tin đăng #BDS-{id} thành công. Lý do: {deleteReason}",
            reason = deleteReason
        });
    }

    // 12. Upload hình ảnh (Hỗ trợ upload 1 hoặc nhiều ảnh cùng lúc)
    [HttpPost("upload")]
    [Authorize]
    public async Task<IActionResult> UploadImage([FromForm] List<IFormFile>? files, IFormFile? file)
    {
        var userId = GetCurrentUserId();
        if (userId.HasValue)
        {
            var user = await _context.Users.FindAsync(userId.Value);
            if (user != null)
            {
                bool canUpload = !user.Role.HasFlag(Role.Admin) && (user.Role.HasFlag(Role.Seller) || user.Role.HasFlag(Role.Landlord) || user.Role.HasFlag(Role.Agent));
                if (!canUpload)
                {
                    return StatusCode(403, new { message = "Chỉ tài khoản có vai trò đăng tin (Người bán, Cho thuê, Môi giới) mới có quyền tải ảnh bất động sản." });
                }
            }
        }

        var allFiles = new List<IFormFile>();
        if (files != null && files.Count > 0) allFiles.AddRange(files);
        if (file != null && !allFiles.Contains(file)) allFiles.Add(file);

        if (allFiles.Count == 0)
            return BadRequest(new { message = "Không tìm thấy file tải lên" });

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        if (!Directory.Exists(uploadsFolder))
            Directory.CreateDirectory(uploadsFolder);

        var urls = new List<string>();
        foreach (var f in allFiles)
        {
            if (f.Length == 0) continue;
            var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext)) continue;

            var uniqueFileName = $"{Guid.NewGuid():N}{ext}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await f.CopyToAsync(stream);
            }
            urls.Add($"/uploads/{uniqueFileName}");
        }

        if (urls.Count == 0)
            return BadRequest(new { message = "Không có ảnh hợp lệ nào được tải lên (chỉ nhận JPG, PNG, WEBP)" });

        return Ok(new 
        { 
            url = urls[0], 
            urls = urls, 
            joinedUrls = string.Join(",", urls),
            count = urls.Count,
            message = $"Đã tải lên {urls.Count} hình ảnh thành công" 
        });
    }

    private int? GetCurrentUserId()
    {
        var subClaim = User.FindFirst("sub")?.Value 
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(subClaim, out var id) ? id : null;
    }

    private static IQueryable<Listing> ProjectLightweight(IQueryable<Listing> query)
    {
        return query.AsNoTracking().Select(l => new Listing
        {
            Id = l.Id,
            Title = l.Title,
            Description = l.Description,
            Price = l.Price,
            Area = l.Area,
            Bedrooms = l.Bedrooms,
            Bathrooms = l.Bathrooms,
            Address = l.Address,
            City = l.City,
            District = l.District,
            Direction = l.Direction,
            Type = l.Type,
            Status = l.Status,
            OwnerId = l.OwnerId,
            CreatedAt = l.CreatedAt,
            UpdatedAt = l.UpdatedAt,
            ImageUrls = l.ImageUrls,
            ViewCount = l.ViewCount,
            IsVip = l.IsVip,
            VipTier = l.VipTier,
            IsVerified = l.IsVerified,
            PriorityTime = l.PriorityTime,
            AutoPushEnabled = l.AutoPushEnabled,
            AutoPushTimes = l.AutoPushTimes,
            AutoPushPerDay = l.AutoPushPerDay,
            AutoPushUseWallet = l.AutoPushUseWallet,
            LastAutoPushedAt = l.LastAutoPushedAt,
            AutoPushCountToday = l.AutoPushCountToday,
            ScheduledAt = l.ScheduledAt,
            DisplayDays = l.DisplayDays,
            ExpiresAt = l.ExpiresAt,
            PropertyFingerprint = l.PropertyFingerprint,
            RejectReason = l.RejectReason,
            Owner = l.Owner == null ? null : new User
            {
                Id = l.Owner.Id,
                FullName = l.Owner.FullName,
                Email = l.Owner.Email,
                Phone = l.Owner.Phone,
                AvatarUrl = l.Owner.AvatarUrl,
                Role = l.Owner.Role,
                IsVerified = l.Owner.IsVerified
            }
        });
    }

    private static object MapToListingDto(Listing l, int totalProviders = 1, decimal? minPrice = null, decimal? maxPrice = null)
    {
        return new
        {
            l.Id,
            l.Title,
            Description = l.Description ?? "",
            Address = l.Address ?? "",
            City = l.City ?? "",
            District = l.District ?? "",
            Direction = l.Direction ?? "",
            l.Price,
            Area = l.Area ?? 0,
            Bedrooms = l.Bedrooms ?? 0,
            Bathrooms = l.Bathrooms ?? 0,
            ImageUrls = l.ImageUrls ?? "",
            IsVip = ResolveVipRank(l) > 0,
            VipTier = ResolveVipRank(l),
            IsVerified = l.IsVerified ?? true,
            ViewCount = l.ViewCount ?? 0,
            l.PriorityTime,
            PushedAt = l.PriorityTime,
            l.AutoPushEnabled,
            l.AutoPushTimes,
            l.AutoPushPerDay,
            l.AutoPushUseWallet,
            l.LastAutoPushedAt,
            l.AutoPushCountToday,
            l.ScheduledAt,
            l.DisplayDays,
            l.ExpiresAt,
            IsScheduled = l.ScheduledAt.HasValue && l.ScheduledAt.Value > DateTime.UtcNow,
            RejectReason = l.RejectReason ?? "",
            Type = l.Type.ToString(),
            Status = l.Status.ToString(),
            l.OwnerId,
            CreatedAt = l.CreatedAt ?? DateTime.UtcNow,
            l.UpdatedAt,
            OwnerName = l.Owner?.FullName,
            OwnerPhone = l.Owner?.Phone,
            OwnerRole = l.Owner?.Role.ToString(),
            PropertyFingerprint = l.PropertyFingerprint,
            TotalProviders = totalProviders,
            MinPrice = minPrice ?? l.Price,
            MaxPrice = maxPrice ?? l.Price
        };
    }

    private static List<object> DeduplicateAndMap(List<Listing> listings, string? sortBy)
    {
        if (listings == null || listings.Count == 0) return new List<object>();

        // Nhóm theo tổ hợp PropertyFingerprint và Type để tin Bán và tin Cho thuê của cùng 1 căn BĐS
        // hiển thị thành 2 Card độc lập trên thanh tìm kiếm (không bị gộp nhầm)
        var groups = listings.GroupBy(l => !string.IsNullOrWhiteSpace(l.PropertyFingerprint) 
            ? $"{l.PropertyFingerprint}_{l.Type}" 
            : $"id_{l.Id}");

        var representativeList = new List<ListingGroupWrapper>();

        foreach (var g in groups)
        {
            var items = g.ToList();
            var totalProviders = items.Count;
            var minPrice = items.Min(x => x.Price);
            var maxPrice = items.Max(x => x.Price);

            Listing primary;
            if (string.Equals(sortBy, "price_asc", StringComparison.OrdinalIgnoreCase))
            {
                primary = items.OrderBy(x => x.Price).First();
            }
            else if (string.Equals(sortBy, "price_desc", StringComparison.OrdinalIgnoreCase))
            {
                primary = items.OrderByDescending(x => x.Price).First();
            }
            else if (string.Equals(sortBy, "views_desc", StringComparison.OrdinalIgnoreCase))
            {
                primary = items.OrderByDescending(x => x.ViewCount ?? 0).First();
            }
            else
            {
                // Phân cấp hiển thị mặc định: VipTier DESC (Kim Cương 3 > Vàng 2 > Bạc 1 > Thường 0) -> (PriorityTime ?? CreatedAt) DESC
                primary = items
                    .OrderByDescending(x => ResolveVipRank(x))
                    .ThenByDescending(x => x.PriorityTime ?? x.CreatedAt ?? DateTime.MinValue)
                    .ThenByDescending(x => x.IsVerified ?? false)
                    .First();
            }

            representativeList.Add(new ListingGroupWrapper
            {
                Primary = primary,
                TotalProviders = totalProviders,
                MinPrice = minPrice,
                MaxPrice = maxPrice
            });
        }

        // Sắp xếp danh sách đại diện: Cấp độ VIP từ cao xuống thấp -> Thời gian đẩy/đăng mới nhất trong cùng phân hạng
        IEnumerable<ListingGroupWrapper> sorted = (sortBy?.ToLower()) switch
        {
            "price_asc" => representativeList.OrderBy(x => x.Primary.Price),
            "price_desc" => representativeList.OrderByDescending(x => x.Primary.Price),
            "area_desc" => representativeList.OrderByDescending(x => x.Primary.Area ?? 0),
            "newest" => representativeList.OrderByDescending(x => x.Primary.CreatedAt ?? DateTime.MinValue),
            "views_desc" => representativeList.OrderByDescending(x => x.Primary.ViewCount ?? 0),
            _ => representativeList
                .OrderByDescending(x => ResolveVipRank(x.Primary))
                .ThenByDescending(x => x.Primary.PriorityTime ?? x.Primary.CreatedAt ?? DateTime.MinValue)
        };

        return sorted.Select(x => MapToListingDto(x.Primary, x.TotalProviders, x.MinPrice, x.MaxPrice)).ToList();
    }

    private static int ResolveVipRank(Listing l)
    {
        if (l.VipTier > 0) return Math.Clamp(l.VipTier, 0, 3);
        return (l.IsVip ?? false) ? 2 : 0;
    }

    private class ListingGroupWrapper
    {
        public Listing Primary { get; set; } = null!;
        public int TotalProviders { get; set; }
        public decimal MinPrice { get; set; }
        public decimal MaxPrice { get; set; }
    }
}

public class CreateListingRequest
{
    public string Title { get; set; } = null!;
    public string Description { get; set; } = "";
    public string Type { get; set; } = "Sale";
    public decimal Price { get; set; }
    public string Address { get; set; } = "";
    public string City { get; set; } = "";
    public string District { get; set; } = "";
    public string Direction { get; set; } = "";
    public double Area { get; set; }
    public int Bedrooms { get; set; }
    public int Bathrooms { get; set; }
    public string? ImageUrls { get; set; }
    public System.Text.Json.JsonElement? Images { get; set; }
    public string? Category { get; set; }
    public string? Legal { get; set; }
    public string? Furniture { get; set; }
    public string? Project { get; set; }
    public bool? IsVip { get; set; } = false;
    public int? VipTier { get; set; }
    public bool? UseWalletForVip { get; set; } = false;
    public DateTime? ScheduledAt { get; set; }
    public int DisplayDays { get; set; } = 15;
    public DateTime? CustomExpiresAt { get; set; }
    public bool? ClearSchedule { get; set; }
}

public class PushListingRequest
{
    public bool UseWallet { get; set; } = false;
}

public class ConfigureAutoPushRequest
{
    public bool Enabled { get; set; } = true;
    public string Times { get; set; } = "08:30,19:30";
    public int PerDay { get; set; } = 2;
    public bool UseWallet { get; set; } = false;
}

public class ApproveListingRequest
{
    public bool PublishNow { get; set; } = false;
}

public class UpgradeTierRequest
{
    public int VipTier { get; set; } = 1;
    public int Days { get; set; } = 7;
    public bool UseWallet { get; set; } = false;
}

public class RejectRequest
{
    public string Reason { get; set; } = "";
}

public class DeleteListingRequest
{
    public string? Reason { get; set; }
}

public class UpdateStatusRequest
{
    public string Status { get; set; } = "Approved";
}
