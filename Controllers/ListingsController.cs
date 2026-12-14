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

        var listings = await ProjectLightweight(query).ToListAsync();

        if (!string.IsNullOrWhiteSpace(city))
        {
            var cityNorm = NormalizeSearchTerm(city);
            listings = listings.Where(l => NormalizeSearchTerm(l.City).Contains(cityNorm)).ToList();
        }

        return Ok(DeduplicateAndMap(listings, null));
    }

    private static readonly string[] KnownSearchCities =
    {
        "ho chi minh", "ha noi", "da nang", "hung yen", "hai phong",
        "can tho", "binh duong", "dong nai", "khanh hoa", "nha trang",
        "quang ninh", "bac ninh", "vung tau", "ba ria vung tau", "da lat", "lam dong", "phu quoc"
    };

    private static string NormalizeSearchTerm(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var s = PropertyFingerprintHelper.RemoveDiacritics(text).ToLowerInvariant();
        s = System.Text.RegularExpressions.Regex.Replace(s, @"[^a-z0-9\s]", " ");
        s = System.Text.RegularExpressions.Regex.Replace(s, @"\s+", " ").Trim();
        s = System.Text.RegularExpressions.Regex.Replace(s, @"\b(?:tp\s*)?hcm\b|\btphcm\b|\bsai\s*gon\b", "ho chi minh");
        return s;
    }

    private static bool MatchesKeyword(Listing l, string kwNorm)
    {
        if (string.IsNullOrEmpty(kwNorm)) return true;

        var titleNorm = NormalizeSearchTerm(l.Title);
        var descNorm = NormalizeSearchTerm(l.Description);
        var addrNorm = NormalizeSearchTerm(l.Address);
        var distNorm = NormalizeSearchTerm(l.District);
        var cityNorm = NormalizeSearchTerm(l.City);
        var combined = $"{titleNorm} {descNorm} {addrNorm} {distNorm} {cityNorm}";

        if (combined.Contains(kwNorm)) return true;

        // Hỗ trợ tìm kiếm kết hợp loại BĐS/dự án + tỉnh/thành (VD: "căn hộ hà nội", "biệt thự hcm")
        foreach (var knownCity in KnownSearchCities)
        {
            var cityRegex = $@"\b{knownCity}\b";
            if (System.Text.RegularExpressions.Regex.IsMatch(kwNorm, cityRegex))
            {
                var remainder = System.Text.RegularExpressions.Regex.Replace(kwNorm, cityRegex, " ");
                remainder = System.Text.RegularExpressions.Regex.Replace(remainder, @"\s+", " ").Trim();
                if (!string.IsNullOrEmpty(remainder))
                {
                    bool cityOk = cityNorm.Contains(knownCity) || addrNorm.Contains(knownCity) || titleNorm.Contains(knownCity);
                    bool remOk = combined.Contains(remainder);
                    if (cityOk && remOk) return true;
                }
                break;
            }
        }

        return false;
    }

    // 1.1 Thống kê xu hướng thị trường & Phân loại loại hình BĐS (Chỉ dành cho Admin hoặc Hội viên Cao cấp còn hiệu lực)
    [HttpGet("market-trends")]
    [Authorize]
    public async Task<IActionResult> GetMarketTrends()
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        bool isAdmin = IsAdminClaim();
        if (!isAdmin)
        {
            var caller = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId.Value)
                .Select(u => new { u.Id, u.IsActive, u.Role, u.CurrentPackage, u.PackageExpiresAt })
                .FirstOrDefaultAsync();
            if (caller == null) return Unauthorized();
            if (!caller.IsActive) return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa." });

            isAdmin = caller.Role.HasFlag(Role.Admin);
            var activePkg = (caller.PackageExpiresAt.HasValue && caller.PackageExpiresAt.Value <= DateTime.UtcNow)
                ? "Thành viên thường"
                : caller.CurrentPackage;

            if (!isAdmin && !SupportsMarketTrendsPackage(activePkg))
            {
                return StatusCode(403, new
                {
                    code = "MARKET_TRENDS_PACKAGE_REQUIRED",
                    currentPackage = activePkg ?? "Thành viên thường",
                    requiredPackage = "Hội viên Cao cấp",
                    message = "Báo cáo xu hướng & thị phần thị trường BĐS chỉ dành cho gói Hội viên Cao cấp còn hiệu lực. Vui lòng nâng cấp để mở khóa!"
                });
            }
        }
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
        var expiredTotal = allListings.Count(l => l.Status == ListingStatus.Expired);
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
            ExpiredListings = expiredTotal,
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

        if (type.HasValue)
            query = query.Where(l => l.Type == type.Value);

        if (isVip.HasValue && isVip.Value)
        {
            var pushedThreshold = nowUtc.AddHours(-48);
            query = query.Where(l =>
                ((l.VipTier > 0 || l.IsVip == true) && (l.VipExpiresAt == null || l.VipExpiresAt > nowUtc))
                || (l.PriorityTime.HasValue && l.PriorityTime.Value >= pushedThreshold));
        }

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

        var results = await ProjectLightweight(query).ToListAsync();

        // Lọc hướng nhà chuẩn hóa (khớp cả "Đông Nam", "Đông - Nam", khoảng trắng thừa)
        if (!string.IsNullOrWhiteSpace(direction))
        {
            var dirNorm = NormalizeSearchTerm(direction);
            if (!string.IsNullOrEmpty(dirNorm))
                results = results.Where(l => NormalizeSearchTerm(l.Direction) == dirNorm).ToList();
        }

        // Lọc văn bản chuẩn hóa tiếng Việt (hỗ trợ cả có dấu, không dấu, City/District/Address/Title/Description & bí danh TP.HCM)
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kwNorm = NormalizeSearchTerm(keyword);
            if (!string.IsNullOrEmpty(kwNorm))
                results = results.Where(l => MatchesKeyword(l, kwNorm)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(city))
        {
            var cityNorm = NormalizeSearchTerm(city);
            if (!string.IsNullOrEmpty(cityNorm))
                results = results.Where(l => NormalizeSearchTerm(l.City).Contains(cityNorm)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            var catNorm = NormalizeSearchTerm(category);
            if (!string.IsNullOrEmpty(catNorm))
            {
                var catSynonyms = catNorm switch
                {
                    "can ho" => new[] { "can ho", "chung cu", "penthouse", "duplex", "officetel" },
                    "shophouse" => new[] { "shophouse", "mat bang", "kiot", "cua hang" },
                    "studio" => new[] { "studio", "duplex", "officetel" },
                    "biet thu" => new[] { "biet thu", "villa", "dinh thu" },
                    "dat" => new[] { "dat", "tho cu", "lo dat" },
                    _ => new[] { catNorm }
                };
                results = results.Where(l =>
                {
                    var text = NormalizeSearchTerm($"{l.Title} {l.Description}");
                    return catSynonyms.Any(syn => text.Contains(syn));
                }).ToList();
            }
        }

        if (!string.IsNullOrWhiteSpace(legal))
        {
            var legNorm = NormalizeSearchTerm(legal);
            if (!string.IsNullOrEmpty(legNorm))
                results = results.Where(l => NormalizeSearchTerm($"{l.Title} {l.Description}").Contains(legNorm)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(furniture))
        {
            var furnNorm = NormalizeSearchTerm(furniture);
            if (!string.IsNullOrEmpty(furnNorm))
                results = results.Where(l => NormalizeSearchTerm($"{l.Title} {l.Description}").Contains(furnNorm)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(project))
        {
            var projNorm = NormalizeSearchTerm(project);
            if (!string.IsNullOrEmpty(projNorm))
                results = results.Where(l => NormalizeSearchTerm($"{l.Title} {l.Description} {l.Address}").Contains(projNorm)).ToList();
        }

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
                .OrderByDescending(l => l.PriorityTime ?? l.CreatedAt ?? DateTime.MinValue)
                .ThenBy(l => l.Price)
                .ToListAsync();

            otherListings = others
                .OrderByDescending(o => ResolveVipRank(o))
                .ThenByDescending(o => o.PriorityTime ?? o.CreatedAt ?? DateTime.MinValue)
                .ThenBy(o => o.Price)
                .Select(o => new
                {
                    o.Id,
                    o.Title,
                    o.Price,
                    Type = o.Type.ToString(),
                    IsVip = ResolveVipRank(o) > 0,
                    VipTier = ResolveVipRank(o),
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
            IsVip = ResolveVipRank(listing) > 0,
            VipTier = ResolveVipRank(listing),
            VipExpiresAt = ResolveVipRank(listing) > 0 ? listing.VipExpiresAt : null,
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
            IsExpired = listing.Status == ListingStatus.Expired || (listing.ExpiresAt.HasValue && listing.ExpiresAt.Value <= DateTime.UtcNow),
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
            .ThenByDescending(l => l.PriorityTime ?? l.CreatedAt ?? DateTime.MinValue)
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
                .ThenByDescending(l => l.PriorityTime ?? l.CreatedAt ?? DateTime.MinValue)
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

        var nowMyUtc = DateTime.UtcNow;
        var result = listings.Select(l =>
        {
            var counterpart = (!string.IsNullOrWhiteSpace(l.PropertyFingerprint) && fpGroups.TryGetValue(l.PropertyFingerprint, out var groupItems))
                ? groupItems.FirstOrDefault(x => x.Id != l.Id && x.Type != l.Type && (x.Status == ListingStatus.Approved || x.Status == ListingStatus.Pending) && (!x.ExpiresAt.HasValue || x.ExpiresAt.Value > nowMyUtc))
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
                VipExpiresAt = ResolveVipRank(l) > 0 ? l.VipExpiresAt : null,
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
                IsExpired = l.Status == ListingStatus.Expired || (l.ExpiresAt.HasValue && l.ExpiresAt.Value <= DateTime.UtcNow),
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

        if (listing.Status == ListingStatus.Sold || listing.Status == ListingStatus.Rented || listing.Status == ListingStatus.Closed)
        {
            return BadRequest(new
            {
                code = "LISTING_CLOSED",
                message = "Tin đăng đã chốt giao dịch hoặc ngừng hiển thị nên không thể phê duyệt mở lại."
            });
        }

        var nowUtc = DateTime.UtcNow;

        // Kiểm tra trùng tin đang hoạt động (Approved, chưa hết hạn) của cùng chủ tin & cùng loại giao dịch trước khi phê duyệt
        var fpToCheck = string.IsNullOrWhiteSpace(listing.PropertyFingerprint)
            ? PropertyFingerprintHelper.GenerateFingerprint(listing.City, listing.District, listing.Address, listing.Area, listing.Bedrooms)
            : listing.PropertyFingerprint;
        var existingApprovedSameOwner = await _context.Listings
            .AsNoTracking()
            .Where(l => l.Id != listing.Id
                     && l.OwnerId == listing.OwnerId
                     && l.Type == listing.Type
                     && l.Status == ListingStatus.Approved
                     && (l.ExpiresAt == null || l.ExpiresAt > nowUtc))
            .Select(l => new { l.Id, l.PropertyFingerprint, l.City, l.District, l.Address, l.Area, l.Bedrooms })
            .ToListAsync();
        var dupApproved = existingApprovedSameOwner.FirstOrDefault(l =>
            l.PropertyFingerprint == fpToCheck
            || PropertyFingerprintHelper.GenerateFingerprint(l.City, l.District, l.Address, l.Area, l.Bedrooms) == fpToCheck);
        if (dupApproved != null)
        {
            return BadRequest(new
            {
                code = "DUPLICATE_ACTIVE_LISTING",
                message = $"Không thể phê duyệt vì người đăng đã có tin cùng loại (#BDS-{dupApproved.Id}) đang hiển thị cho bất động sản này."
            });
        }

        listing.PropertyFingerprint = fpToCheck;
        listing.Status = ListingStatus.Approved;
        listing.IsVerified = true;
        listing.RejectReason = null;
        listing.UpdatedAt = nowUtc;

        // Nếu Admin chọn công khai ngay hoặc giờ hẹn đã qua: xóa hẹn giờ và tính lại thời hạn từ hiện tại
        if (listing.ScheduledAt.HasValue && (listing.ScheduledAt.Value <= nowUtc || req?.PublishNow == true))
        {
            listing.ScheduledAt = null;
            listing.ExpiresAt = listing.DisplayDays > 0 ? nowUtc.AddDays(listing.DisplayDays) : null;
        }
        else if (listing.ScheduledAt.HasValue && listing.DisplayDays > 0 && (!listing.ExpiresAt.HasValue || listing.ExpiresAt.Value <= listing.ScheduledAt.Value))
        {
            listing.ExpiresAt = listing.ScheduledAt.Value.AddDays(listing.DisplayDays);
        }
        else if (!listing.ScheduledAt.HasValue && listing.DisplayDays > 0 && (!listing.ExpiresAt.HasValue || listing.ExpiresAt.Value <= nowUtc))
        {
            // Trường hợp tin nằm ở trạng thái chờ duyệt quá lâu dẫn tới ExpiresAt cũ đã qua: cấp lại đủ số ngày hiển thị từ lúc được duyệt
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
        listing.AutoPushEnabled = false;
        listing.VipTier = 0;
        listing.IsVip = false;
        listing.VipExpiresAt = null;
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

        // Kiểm tra quyền sở hữu / Admin TRƯỚC khi kiểm tra trạng thái để tránh lộ RejectReason của tài khoản khác
        bool isAdmin = IsAdminClaim();
        if (listing.OwnerId != userId.Value && !isAdmin)
            return Forbid();

        // CHẶN ĐẨY TIN ĐỐI VỚI TIN BỊ TỪ CHỐI, ĐÃ ĐÓNG, CHƯA DUYỆT HOẶC CHƯA TỚI GIỜ ĐĂNG
        if (listing.Status == ListingStatus.Rejected)
        {
            return BadRequest(new 
            { 
                code = "LISTING_REJECTED", 
                message = $"Không thể đẩy tin! Tin đăng này đã bị Ban quản trị từ chối kiểm duyệt (Lý do: {listing.RejectReason ?? "Nội dung chưa đạt tiêu chuẩn"}). Bạn không thể sử dụng gói đẩy tin cho tin đã bị từ chối." 
            });
        }

        if (listing.Status == ListingStatus.Sold || listing.Status == ListingStatus.Rented || listing.Status == ListingStatus.Closed || listing.Status == ListingStatus.Hidden)
        {
            return BadRequest(new
            {
                code = "LISTING_CLOSED",
                message = "Tin đăng này đã chốt giao dịch, đang ẩn hoặc ngừng hiển thị. Không thể thực hiện đẩy tin!"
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

        if (listing.Status == ListingStatus.Expired || (listing.ExpiresAt.HasValue && listing.ExpiresAt.Value <= DateTime.UtcNow))
        {
            return BadRequest(new
            {
                code = "LISTING_EXPIRED",
                message = "Tin đăng này đã hết hạn hiển thị nên không thể đẩy tin. Vui lòng gia hạn hoặc đăng lại tin mới!"
            });
        }

        var nowUtc = DateTime.UtcNow;
        const long retailPushFee = 15000;
        bool paidWithWallet = false;

        await using var dbTx = await _context.Database.BeginTransactionAsync();
        var user = await LoadUserForUpdateAsync(userId.Value);
        if (user == null)
        {
            await dbTx.RollbackAsync();
            return NotFound();
        }
        if (!user.IsActive)
        {
            await dbTx.RollbackAsync();
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể thực hiện đẩy tin." });
        }

        isAdmin = isAdmin || user.Role.HasFlag(Role.Admin);

        if (!isAdmin)
        {
            bool preferWallet = req?.UseWallet == true;
            long totalBalance = user.WalletBalance + user.PromoBalance;

            if (preferWallet)
            {
                if (totalBalance < retailPushFee)
                {
                    await dbTx.RollbackAsync();
                    return BadRequest(new
                    {
                        code = "INSUFFICIENT_BALANCE",
                        walletFee = retailPushFee,
                        totalBalance,
                        missingAmount = retailPushFee - totalBalance,
                        message = $"Số dư ví không đủ {retailPushFee:N0} đ để đẩy tin lẻ (còn thiếu {retailPushFee - totalBalance:N0} đ). Vui lòng nạp thêm tiền vào ví!"
                    });
                }

                long usePromo = Math.Min(user.PromoBalance, retailPushFee);
                long useMain = retailPushFee - usePromo;
                user.PromoBalance -= usePromo;
                user.WalletBalance -= useMain;
                paidWithWallet = true;

                _context.PackageTransactions.Add(new PackageTransaction
                {
                    TransactionCode = $"PSH-{nowUtc:MMddHHmmssfff}-{listing.Id}",
                    UserId = user.Id,
                    UserName = user.FullName ?? string.Empty,
                    UserEmail = user.Email ?? string.Empty,
                    UserPhone = user.Phone,
                    PackageId = "push_retail_direct",
                    PackageName = $"Đẩy tin lẻ trực tiếp (#BDS-{listing.Id})",
                    AddedPushes = 0,
                    Amount = retailPushFee,
                    PaymentMethod = "WALLET",
                    Status = "Thành công",
                    IsRetail = true,
                    CreatedAt = nowUtc
                });
            }
            else if (user.RemainingPushes > 0)
            {
                user.RemainingPushes -= 1;
            }
            else
            {
                await dbTx.RollbackAsync();
                return BadRequest(new
                {
                    code = "OUT_OF_PUSHES",
                    canPayWithWallet = totalBalance >= retailPushFee,
                    walletFee = retailPushFee,
                    totalBalance,
                    message = "Bạn đã sử dụng hết lượt đẩy tin. Có thể dùng 15.000 đ từ Số dư Ví hoặc mua thêm lượt đẩy!"
                });
            }
        }

        listing.PriorityTime = nowUtc;
        listing.UpdatedAt = nowUtc;
        await _context.SaveChangesAsync();
        await dbTx.CommitAsync();

        var remainingText = isAdmin ? "vô hạn (Quyền Admin)" : $"{user.RemainingPushes} lượt";
        var payNote = paidWithWallet ? " (Đã trừ 15.000 đ từ Ví)" : "";
        return Ok(new
        {
            message = $"🚀 Đã đẩy tin lên đầu danh sách thành công!{payNote} Lượt đẩy còn lại: {remainingText}",
            remainingPushes = user.RemainingPushes,
            walletBalance = user.WalletBalance,
            promoBalance = user.PromoBalance,
            totalBalance = user.WalletBalance + user.PromoBalance,
            priorityTime = listing.PriorityTime
        });
    }

    // 8.0b Đẩy đồng loạt tất cả tin đăng hợp lệ của người dùng (Bulk Push)
    [HttpPut("push-all")]
    [Authorize]
    public async Task<IActionResult> PushAllListings([FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] PushListingRequest? req = null)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var nowUtc = DateTime.UtcNow;
        await using var dbTx = await _context.Database.BeginTransactionAsync();
        var user = await LoadUserForUpdateAsync(userId.Value);
        if (user == null)
        {
            await dbTx.RollbackAsync();
            return NotFound(new { message = "Không tìm thấy thông tin tài khoản người dùng" });
        }
        if (!user.IsActive)
        {
            await dbTx.RollbackAsync();
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể thực hiện đẩy tin." });
        }

        bool isAdmin = IsAdminClaim() || user.Role.HasFlag(Role.Admin);
        NormalizeExpiredPackage(user, nowUtc);
        if (!isAdmin && !SupportsBulkPushPackage(user.CurrentPackage))
        {
            await dbTx.RollbackAsync();
            return StatusCode(403, new
            {
                code = "BULK_PUSH_PACKAGE_REQUIRED",
                currentPackage = user.CurrentPackage ?? "Thành viên thường",
                requiredPackage = "Hội viên Cơ bản",
                message = "Tính năng Đẩy đồng loạt toàn bộ tin đăng chỉ áp dụng từ gói Hội viên Cơ bản trở lên còn hiệu lực. Bạn vẫn có thể đẩy lẻ từng tin hoặc nâng cấp Gói Hội viên!"
            });
        }

        // Lọc toàn bộ tin hợp lệ của chính user: Approved, không bị từ chối/đóng, đã qua giờ hẹn và chưa hết hạn
        var eligibleListings = await _context.Listings
            .Where(l => l.OwnerId == userId.Value
                        && l.Status == ListingStatus.Approved
                        && (!l.ScheduledAt.HasValue || l.ScheduledAt.Value <= nowUtc)
                        && (!l.ExpiresAt.HasValue || l.ExpiresAt.Value > nowUtc))
            .OrderByDescending(l => l.PriorityTime ?? l.CreatedAt ?? DateTime.MinValue)
            .ToListAsync();

        int eligibleCount = eligibleListings.Count;
        if (eligibleCount == 0)
        {
            await dbTx.RollbackAsync();
            return BadRequest(new
            {
                code = "NO_ELIGIBLE_LISTINGS",
                eligibleCount = 0,
                message = "Bạn hiện không có tin đăng nào đang hiển thị công khai hợp lệ để đẩy (tin đang chờ duyệt, hẹn giờ, hết hạn, bị từ chối hoặc đã chốt giao dịch sẽ không được đẩy)."
            });
        }

        const long retailPushFee = 15000;
        int currentPushes = Math.Max(0, user.RemainingPushes);
        long totalBalance = user.WalletBalance + user.PromoBalance;

        int usedPushes = 0;
        int shortfallCount = 0;
        long walletFeePaid = 0;

        if (!isAdmin)
        {
            usedPushes = Math.Min(currentPushes, eligibleCount);
            shortfallCount = eligibleCount - usedPushes;
            long walletNeeded = (long)shortfallCount * retailPushFee;

            if (shortfallCount > 0)
            {
                if (req?.UseWallet != true)
                {
                    await dbTx.RollbackAsync();
                    return BadRequest(new
                    {
                        code = "OUT_OF_PUSHES",
                        eligibleCount,
                        currentPushes,
                        usedPushes,
                        shortfallCount,
                        unitFee = retailPushFee,
                        walletFee = walletNeeded,
                        totalBalance,
                        canPayWithWallet = totalBalance >= walletNeeded,
                        missingAmount = Math.Max(0L, walletNeeded - totalBalance),
                        message = usedPushes > 0
                            ? $"Bạn có {eligibleCount} tin hợp lệ nhưng chỉ còn {currentPushes} lượt đẩy. Hệ thống cần dùng hết {usedPushes} lượt hiện có và bù thêm {walletNeeded:N0} đ từ Số dư Ví cho {shortfallCount} tin còn thiếu!"
                            : $"Bạn đã hết lượt đẩy tin. Cần {walletNeeded:N0} đ từ Số dư Ví để đẩy đồng loạt {eligibleCount} tin đăng (15.000 đ/tin)!"
                    });
                }

                if (totalBalance < walletNeeded)
                {
                    await dbTx.RollbackAsync();
                    long missingAmount = walletNeeded - totalBalance;
                    return BadRequest(new
                    {
                        code = "INSUFFICIENT_BALANCE",
                        eligibleCount,
                        currentPushes,
                        usedPushes,
                        shortfallCount,
                        unitFee = retailPushFee,
                        walletFee = walletNeeded,
                        totalBalance,
                        missingAmount,
                        message = $"Số dư ví không đủ {walletNeeded:N0} đ để bù cho {shortfallCount} tin còn thiếu (còn thiếu {missingAmount:N0} đ). Vui lòng nạp thêm tiền vào Ví BĐS hoặc mua thêm lượt đẩy!"
                    });
                }

                // Trừ hết số lượt đẩy còn lại trước, phần thiếu trừ từ PromoBalance trước rồi tới WalletBalance
                user.RemainingPushes -= usedPushes;
                long usePromo = Math.Min(user.PromoBalance, walletNeeded);
                long useMain = walletNeeded - usePromo;
                user.PromoBalance -= usePromo;
                user.WalletBalance -= useMain;
                walletFeePaid = walletNeeded;

                _context.PackageTransactions.Add(new PackageTransaction
                {
                    TransactionCode = $"PBL-{nowUtc:MMddHHmmssfff}-{user.Id}",
                    UserId = user.Id,
                    UserName = user.FullName ?? string.Empty,
                    UserEmail = user.Email ?? string.Empty,
                    UserPhone = user.Phone,
                    PackageId = "push_bulk_wallet",
                    PackageName = usedPushes > 0
                        ? $"Đẩy đồng loạt {eligibleCount} tin (dùng {usedPushes} lượt + bù ví {shortfallCount} tin)"
                        : $"Đẩy đồng loạt {eligibleCount} tin trực tiếp bằng Ví",
                    AddedPushes = 0,
                    Amount = walletNeeded,
                    PaymentMethod = "WALLET",
                    Status = "Thành công",
                    IsRetail = true,
                    CreatedAt = nowUtc
                });
            }
            else
            {
                user.RemainingPushes -= usedPushes;
            }
        }

        foreach (var listing in eligibleListings)
        {
            listing.PriorityTime = nowUtc;
            listing.UpdatedAt = nowUtc;
        }

        await _context.SaveChangesAsync();
        await dbTx.CommitAsync();

        var remainingText = isAdmin ? "vô hạn (Quyền Admin)" : $"{user.RemainingPushes} lượt";
        string costSummary = isAdmin
            ? " (Miễn phí - Quyền Admin)"
            : walletFeePaid > 0
                ? (usedPushes > 0
                    ? $" (Đã dùng {usedPushes} lượt đẩy + trừ {walletFeePaid:N0} đ từ Ví)"
                    : $" (Đã trừ {walletFeePaid:N0} đ từ Ví)")
                : $" (Đã dùng {usedPushes} lượt đẩy)";

        return Ok(new
        {
            message = $"🚀 Đã đẩy đồng loạt {eligibleCount} tin đăng lên đầu danh sách thành công!{costSummary} Lượt đẩy còn lại: {remainingText}",
            pushedCount = eligibleCount,
            pushedIds = eligibleListings.Select(l => l.Id).ToList(),
            usedPushes,
            shortfallCount,
            walletFeePaid,
            remainingPushes = user.RemainingPushes,
            walletBalance = user.WalletBalance,
            promoBalance = user.PromoBalance,
            totalBalance = user.WalletBalance + user.PromoBalance,
            priorityTime = nowUtc
        });
    }

    // 8.0c Nâng cấp Tin Nổi bật / VIP (2 hạng gọn: 0 = Tin Thường miễn phí, 1 = Tin Nổi bật / VIP theo 7 / 15 / 30 ngày)
    [HttpPut("{id}/upgrade-vip")]
    [Authorize]
    public async Task<IActionResult> UpgradeListingVip(int id, [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] UpgradeTierRequest? req = null)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var listing = await _context.Listings.FindAsync(id);
        if (listing == null) return NotFound(new { message = "Không tìm thấy tin đăng" });

        bool isAdmin = IsAdminClaim();
        if (listing.OwnerId != userId.Value && !isAdmin)
            return Forbid();

        var nowUtc = DateTime.UtcNow;

        // Chỉ cho phép nâng cấp Tin Nổi bật / VIP trên tin đã duyệt công khai, đã tới giờ hiển thị và còn hạn
        if (listing.Status == ListingStatus.Pending)
            return BadRequest(new { code = "LISTING_PENDING", message = "Tin đăng đang chờ Ban quản trị duyệt. Vui lòng nâng cấp Tin Nổi bật / VIP sau khi tin được phê duyệt công khai!" });
        if (listing.Status == ListingStatus.Rejected)
            return BadRequest(new { code = "LISTING_REJECTED", message = "Tin đăng đã bị từ chối kiểm duyệt, không thể nâng cấp Tin Nổi bật / VIP!" });
        if (listing.Status == ListingStatus.Sold || listing.Status == ListingStatus.Rented || listing.Status == ListingStatus.Closed || listing.Status == ListingStatus.Hidden)
            return BadRequest(new { code = "LISTING_CLOSED", message = "Tin đăng đã chốt giao dịch, đang ẩn hoặc ngừng hiển thị nên không thể nâng cấp Tin Nổi bật / VIP!" });
        if (listing.Status == ListingStatus.Expired || (listing.ExpiresAt.HasValue && listing.ExpiresAt.Value <= nowUtc))
            return BadRequest(new { code = "LISTING_EXPIRED", message = "Tin đăng đã hết hạn hiển thị nên không thể nâng cấp Tin Nổi bật / VIP!" });
        if (listing.ScheduledAt.HasValue && listing.ScheduledAt.Value > nowUtc)
            return BadRequest(new { code = "LISTING_SCHEDULED", message = "Tin đăng đang hẹn giờ công khai. Hãy bấm 'Đăng ngay' hoặc đợi tới giờ hiển thị rồi mới nâng cấp Tin Nổi bật / VIP!" });

        int days = req?.Days ?? 7;
        (long walletPrice, int pushCost) = days switch
        {
            7 => (150000L, 10),
            15 => (270000L, 18),
            30 => (450000L, 30),
            _ => (-1L, -1)
        };
        if (walletPrice < 0)
            return BadRequest(new { message = "Thời hạn nâng cấp Tin Nổi bật / VIP chỉ hỗ trợ 7 ngày, 15 ngày hoặc 30 ngày." });

        bool useWallet = req?.UseWallet == true;
        bool paidWithWallet = false;
        int pushesUsed = 0;
        long walletFeePaid = 0;

        await using var dbTx = await _context.Database.BeginTransactionAsync();
        var user = await LoadUserForUpdateAsync(userId.Value);
        if (user == null)
        {
            await dbTx.RollbackAsync();
            return NotFound(new { message = "Không tìm thấy thông tin tài khoản người dùng" });
        }
        if (!user.IsActive)
        {
            await dbTx.RollbackAsync();
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể nâng cấp Tin Nổi bật / VIP." });
        }

        isAdmin = isAdmin || user.Role.HasFlag(Role.Admin);

        if (!isAdmin)
        {
            long totalBalance = user.WalletBalance + user.PromoBalance;
            if (useWallet)
            {
                if (totalBalance < walletPrice)
                {
                    await dbTx.RollbackAsync();
                    long missing = walletPrice - totalBalance;
                    return BadRequest(new
                    {
                        code = "INSUFFICIENT_BALANCE",
                        days,
                        walletFee = walletPrice,
                        totalBalance,
                        missingAmount = missing,
                        message = $"Số dư ví không đủ {walletPrice:N0} đ để nâng cấp Tin Nổi bật {days} ngày (còn thiếu {missing:N0} đ). Vui lòng nạp thêm vào Ví BĐS!"
                    });
                }

                long usePromo = Math.Min(user.PromoBalance, walletPrice);
                long useMain = walletPrice - usePromo;
                user.PromoBalance -= usePromo;
                user.WalletBalance -= useMain;
                paidWithWallet = true;
                walletFeePaid = walletPrice;

                _context.PackageTransactions.Add(new PackageTransaction
                {
                    TransactionCode = $"VIP-{nowUtc:MMddHHmmssfff}-{listing.Id}",
                    UserId = user.Id,
                    UserName = user.FullName ?? string.Empty,
                    UserEmail = user.Email ?? string.Empty,
                    UserPhone = user.Phone,
                    PackageId = "upgrade_vip",
                    PackageName = $"Nâng cấp Tin Nổi bật / VIP {days} ngày (#BDS-{listing.Id})",
                    AddedPushes = 0,
                    Amount = walletPrice,
                    PaymentMethod = "WALLET",
                    Status = "Thành công",
                    IsRetail = true,
                    CreatedAt = nowUtc
                });
            }
            else
            {
                if (user.RemainingPushes < pushCost)
                {
                    await dbTx.RollbackAsync();
                    return BadRequest(new
                    {
                        code = "OUT_OF_PUSHES",
                        days,
                        requiredPushes = pushCost,
                        currentPushes = user.RemainingPushes,
                        walletFee = walletPrice,
                        totalBalance,
                        canPayWithWallet = totalBalance >= walletPrice,
                        missingAmount = Math.Max(0L, walletPrice - totalBalance),
                        message = $"Cần {pushCost} lượt đẩy để quy đổi gói Tin Nổi bật {days} ngày (bạn hiện có {user.RemainingPushes} lượt). Bạn có thể chọn thanh toán {walletPrice:N0} đ từ Số dư Ví BĐS!"
                    });
                }

                user.RemainingPushes -= pushCost;
                pushesUsed = pushCost;
            }
        }

        // Nếu đang là Tin Nổi bật / VIP còn hạn -> cộng dồn ngày; ngược lại tính từ hiện tại
        var baseVipStart = (ResolveVipRank(listing) > 0 && listing.VipExpiresAt.HasValue && listing.VipExpiresAt.Value > nowUtc)
            ? listing.VipExpiresAt.Value
            : nowUtc;
        var newVipExpiry = baseVipStart.AddDays(days);
        listing.VipTier = 1;
        listing.IsVip = true;
        listing.VipExpiresAt = newVipExpiry;
        // Đảm bảo thời hạn hiển thị gốc của tin không ngắn hơn thời hạn gói VIP vừa trả phí (nếu không phải Vĩnh viễn)
        bool extendedListingExpiry = false;
        if (listing.ExpiresAt.HasValue && listing.ExpiresAt.Value < newVipExpiry)
        {
            listing.ExpiresAt = newVipExpiry;
            var totalSpanDays = (int)Math.Ceiling((newVipExpiry - (listing.ScheduledAt ?? listing.CreatedAt ?? nowUtc)).TotalDays);
            if (totalSpanDays > listing.DisplayDays)
                listing.DisplayDays = Math.Clamp(totalSpanDays, 1, 3650);
            extendedListingExpiry = true;
        }
        listing.PriorityTime = nowUtc;
        listing.UpdatedAt = nowUtc;

        await _context.SaveChangesAsync();
        await dbTx.CommitAsync();

        string costNote = isAdmin
            ? " (Miễn phí - Quyền Admin)"
            : paidWithWallet
                ? $" (Đã trừ {walletFeePaid:N0} đ từ Ví BĐS)"
                : $" (Đã quy đổi {pushesUsed} lượt đẩy)";
        string expiryExtendNote = extendedListingExpiry
            ? $" Hạn hiển thị tin cũng đã tự động đồng bộ tới {newVipExpiry.ToLocalTime():dd/MM/yyyy}."
            : "";

        return Ok(new
        {
            message = $"⭐ Đã nâng cấp Tin Nổi bật / VIP {days} ngày thành công!{costNote} Tin đã được đưa lên Top đầu trang tìm kiếm.{expiryExtendNote}",
            vipTier = 1,
            isVip = true,
            vipExpiresAt = listing.VipExpiresAt,
            expiresAt = listing.ExpiresAt,
            days,
            paidWithWallet,
            walletFeePaid,
            pushesUsed,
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

        // Kiểm tra quyền gói Hội viên: chỉ Admin hoặc tài khoản đang dùng Hội viên Tiêu chuẩn / Cao cấp còn hạn mới được bật Đẩy tin tự động
        bool isAdmin = IsAdminClaim();
        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null) return NotFound(new { message = "Không tìm thấy thông tin tài khoản người dùng" });
        if (!user.IsActive) return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể bật đẩy tin tự động." });

        if (NormalizeExpiredPackage(user, DateTime.UtcNow))
        {
            await _context.SaveChangesAsync();
        }

        isAdmin = isAdmin || user.Role.HasFlag(Role.Admin);
        if (!isAdmin && !SupportsAutoPushPackage(user.CurrentPackage))
        {
            return StatusCode(403, new
            {
                code = "AUTO_PUSH_PACKAGE_REQUIRED",
                currentPackage = user.CurrentPackage,
                message = "Tính năng Đẩy tin tự động theo giờ vàng chỉ áp dụng cho gói Hội viên Tiêu chuẩn hoặc Hội viên Cao cấp còn hiệu lực. Vui lòng nâng cấp gói Hội viên để sử dụng!"
            });
        }

        if (listing.Status == ListingStatus.Pending)
        {
            return BadRequest(new { code = "LISTING_PENDING", message = "Tin đăng đang chờ Ban quản trị kiểm duyệt, vui lòng bật lịch đẩy tự động sau khi tin được phê duyệt!" });
        }

        if (listing.Status == ListingStatus.Rejected || listing.Status == ListingStatus.Sold || listing.Status == ListingStatus.Rented || listing.Status == ListingStatus.Closed || listing.Status == ListingStatus.Hidden)
        {
            return BadRequest(new { message = "Tin đăng đã bị từ chối, đang ẩn hoặc đã chốt giao dịch, không thể bật lịch đẩy tin tự động!" });
        }

        if (listing.Status == ListingStatus.Expired || (listing.ExpiresAt.HasValue && listing.ExpiresAt.Value <= DateTime.UtcNow))
        {
            return BadRequest(new { code = "LISTING_EXPIRED", message = "Tin đăng đã hết hạn hiển thị, không thể bật lịch đẩy tin tự động!" });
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

        int maxSlotsAllowed = GetMaxAutoPushPerDay(user.CurrentPackage, isAdmin);
        int requestedPerDay = req.PerDay > 0 ? req.PerDay : validSlots.Count;
        if (!isAdmin && (validSlots.Count > maxSlotsAllowed || requestedPerDay > maxSlotsAllowed))
        {
            return StatusCode(403, new
            {
                code = "AUTO_PUSH_LIMIT_EXCEEDED",
                currentPackage = user.CurrentPackage ?? "Thành viên thường",
                maxPerDay = maxSlotsAllowed,
                message = $"Gói {user.CurrentPackage} hỗ trợ tối đa {maxSlotsAllowed} khung giờ đẩy tự động/ngày. Nâng cấp lên Hội viên Cao cấp để mở khóa tối đa 4 khung giờ vàng/ngày!"
            });
        }

        listing.AutoPushEnabled = true;
        listing.AutoPushTimes = string.Join(",", validSlots.Take(maxSlotsAllowed));
        listing.AutoPushPerDay = Math.Clamp(requestedPerDay, 1, maxSlotsAllowed);
        listing.AutoPushUseWallet = req.UseWallet;
        listing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(new
        {
            message = $"Đã bật đẩy tin tự động lúc {listing.AutoPushTimes} (tối đa {listing.AutoPushPerDay} lần/ngày).",
            autoPushEnabled = listing.AutoPushEnabled,
            autoPushTimes = listing.AutoPushTimes,
            autoPushPerDay = listing.AutoPushPerDay,
            autoPushUseWallet = listing.AutoPushUseWallet,
            maxPerDay = maxSlotsAllowed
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

        bool isAdmin = IsAdminClaim();
        if (listing.OwnerId != userId.Value && !isAdmin)
            return Forbid();

        if (!isAdmin)
        {
            var actor = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value);
            if (actor == null || !actor.IsActive)
                return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể thay đổi trạng thái tin đăng." });
        }

        if (Enum.TryParse<ListingStatus>(req.Status, true, out var newStatus))
        {
            var oldStatus = listing.Status;

            // PHÂN QUYỀN CHUYỂN TRẠNG THÁI CHẶT CHẼ:
            // Chủ tin KHÔNG được tự chuyển sang Approved/Pending/Rejected/Expired (chống bypass kiểm duyệt Admin)
            // và chỉ được chốt Sold (cho tin Sale), Rented (cho tin Rent), Closed hoặc Hidden từ tin đang Approved.
            if (!isAdmin)
            {
                bool allowedTarget = newStatus == ListingStatus.Sold
                    || newStatus == ListingStatus.Rented
                    || newStatus == ListingStatus.Closed
                    || newStatus == ListingStatus.Hidden;
                if (!allowedTarget)
                {
                    return StatusCode(403, new
                    {
                        message = "Bạn không có quyền tự phê duyệt hoặc thay đổi trạng thái kiểm duyệt của tin đăng."
                    });
                }
                if (oldStatus != ListingStatus.Approved)
                {
                    return BadRequest(new
                    {
                        message = "Chỉ có thể đánh dấu Đã bán / Đã cho thuê / Ngừng giao dịch đối với tin đăng đang hiển thị (Đã duyệt)."
                    });
                }
                if (newStatus == ListingStatus.Sold && listing.Type != PropertyType.Sale)
                {
                    return BadRequest(new { message = "Không thể đánh dấu 'Đã bán' cho tin Cho thuê. Vui lòng chọn 'Đã cho thuê'." });
                }
                if (newStatus == ListingStatus.Rented && listing.Type != PropertyType.Rent)
                {
                    return BadRequest(new { message = "Không thể đánh dấu 'Đã cho thuê' cho tin Mua bán. Vui lòng chọn 'Đã bán'." });
                }
            }

            listing.Status = newStatus;
            if (newStatus != ListingStatus.Approved)
            {
                listing.AutoPushEnabled = false;
                listing.VipTier = 0;
                listing.IsVip = false;
                listing.VipExpiresAt = null;
            }
            listing.UpdatedAt = DateTime.UtcNow;

            int closedRentCount = 0;
            // ĐỒNG BỘ TRẠNG THÁI TỰ ĐỘNG KHI CHỐT GIAO DỊCH:
            // Khi tin 'Sale' đã duyệt chuyển sang 'Sold' (Đã bán): Tự động đóng các tin 'Rent' của CÙNG CHỦ TIN (OwnerId)
            // có cùng PropertyFingerprint hoặc cùng địa chỉ BĐS đang Approved/Pending (tránh tấn công đóng tin của user khác).
            if (listing.Type == PropertyType.Sale && newStatus == ListingStatus.Sold && (oldStatus == ListingStatus.Approved || isAdmin))
            {
                var fp = listing.PropertyFingerprint;
                if (string.IsNullOrWhiteSpace(fp))
                {
                    fp = PropertyFingerprintHelper.GenerateFingerprint(listing.City, listing.District, listing.Address, listing.Area, listing.Bedrooms);
                    listing.PropertyFingerprint = fp;
                }

                var cleanAddr = PropertyFingerprintHelper.CleanString(listing.Address ?? "", isAdminUnit: false);
                var cleanDist = PropertyFingerprintHelper.CleanString(listing.District ?? "", isAdminUnit: true);
                var cleanCity = PropertyFingerprintHelper.CleanString(listing.City ?? "", isAdminUnit: true);

                // Chỉ truy vấn các tin Cho thuê của cùng OwnerId (hiệu năng cao & bảo mật phân quyền)
                var candidateRents = await _context.Listings
                    .Where(l => l.Id != listing.Id 
                             && l.OwnerId == listing.OwnerId
                             && l.Type == PropertyType.Rent 
                             && (l.Status == ListingStatus.Approved || l.Status == ListingStatus.Pending))
                    .ToListAsync();

                var matchingRents = candidateRents.Where(l => 
                {
                    if (!string.IsNullOrWhiteSpace(fp) && !string.IsNullOrWhiteSpace(l.PropertyFingerprint) && l.PropertyFingerprint == fp)
                        return true;
                    var cAddr = PropertyFingerprintHelper.CleanString(l.Address ?? "", isAdminUnit: false);
                    var cDist = PropertyFingerprintHelper.CleanString(l.District ?? "", isAdminUnit: true);
                    var cCity = PropertyFingerprintHelper.CleanString(l.City ?? "", isAdminUnit: true);
                    return !string.IsNullOrWhiteSpace(cleanAddr) && cAddr == cleanAddr && cDist == cleanDist && cCity == cleanCity;
                }).ToList();

                foreach (var rentListing in matchingRents)
                {
                    rentListing.Status = ListingStatus.Closed;
                    rentListing.AutoPushEnabled = false;
                    rentListing.VipTier = 0;
                    rentListing.IsVip = false;
                    rentListing.VipExpiresAt = null;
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
        if (!user.IsActive)
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể đăng tin bất động sản." });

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
        if (!IsKycApproved(user))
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
        if (request.Address.Trim().Length > 500)
            return BadRequest(new { message = "Địa chỉ chi tiết không được vượt quá 500 ký tự." });

        // 5. Kiểm tra Mức giá (số nguyên >= 1.000.000 VNĐ)
        if (request.Price < 1000000 || request.Price % 1 != 0)
            return BadRequest(new { message = "Mức giá phải là số nguyên tối thiểu từ 1.000.000 VNĐ trở lên." });

        // 6. Kiểm tra Diện tích (số > 0 m²)
        if (request.Area <= 0)
            return BadRequest(new { message = "Diện tích bất động sản bắt buộc phải lớn hơn 0 m²." });

        // 7. Kiểm tra Mô tả chi tiết (tối thiểu 30 ký tự)
        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length < 30)
            return BadRequest(new { message = "Nội dung mô tả chi tiết bắt buộc phải có tối thiểu 30 ký tự để cung cấp đủ thông tin cho người xem." });

        // 8. BẮT BUỘC PHẢI CÓ ÍT NHẤT 1 HÌNH ẢNH THỰC TẾ (chặn chuỗi chỉ có dấu phẩy/khoảng trắng & URL scheme không an toàn) & KIỂM TRA ĐỘ DÀI ImageUrls
        var cleanedCreateImages = (request.ImageUrls ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (cleanedCreateImages.Count == 0)
            return BadRequest(new { message = "Vui lòng tải lên ít nhất 1 hình ảnh thực tế của bất động sản. Tin đăng bắt buộc phải có ảnh!" });
        if (cleanedCreateImages.Any(u => !IsSafeImageUrl(u)))
            return BadRequest(new { message = "Đường dẫn hình ảnh không hợp lệ (chỉ chấp nhận ảnh tải lên hệ thống hoặc đường dẫn http/https)." });
        request.ImageUrls = string.Join(",", cleanedCreateImages);
        if (request.ImageUrls.Length > 1000)
            return BadRequest(new { message = "Danh sách đường dẫn hình ảnh vượt quá giới hạn tối đa (1.000 ký tự / khoảng 20 ảnh). Vui lòng giảm bớt số lượng ảnh!" });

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
        // Chặn trùng lặp nếu tài khoản đã có tin cùng loại (Type) đang hoạt động (Approved hoặc Pending) và CHƯA HẾT HẠN,
        // đối chiếu cả mã PropertyFingerprint đã lưu lẫn mã chuẩn hóa mới để tương thích dữ liệu cũ.
        var nowCheckUtc = DateTime.UtcNow;
        var ownActiveCandidates = await _context.Listings
            .Where(l => l.OwnerId == userId.Value
                     && l.Type == pType
                     && (l.Status == ListingStatus.Approved || l.Status == ListingStatus.Pending)
                     && (l.ExpiresAt == null || l.ExpiresAt > nowCheckUtc))
            .Select(l => new { l.Id, l.PropertyFingerprint, l.City, l.District, l.Address, l.Area, l.Bedrooms })
            .ToListAsync();

        var duplicateOwnListing = ownActiveCandidates.FirstOrDefault(l =>
            l.PropertyFingerprint == fingerprint
            || PropertyFingerprintHelper.GenerateFingerprint(l.City, l.District, l.Address, l.Area, l.Bedrooms) == fingerprint);

        if (duplicateOwnListing != null)
        {
            var typeLabel = pType == PropertyType.Sale ? "Bán" : "Cho thuê";
            return BadRequest(new { 
                message = $"Bạn đã có một tin đăng {typeLabel} đang hoạt động cho bất động sản này. Vui lòng cập nhật hoặc đẩy tin cũ thay vì đăng trùng." 
            });
        }

        // Tin đăng của Seller/Landlord/Agent tạo ra ở trạng thái Chờ duyệt (Pending)
        var initialStatus = ListingStatus.Pending;

        var desc = request.Description?.Trim() ?? "";
        var extraDetails = new List<string>();
        if (!string.IsNullOrWhiteSpace(request.Category)) extraDetails.Add($"Loại BĐS: {request.Category.Trim()}");
        if (!string.IsNullOrWhiteSpace(request.Legal)) extraDetails.Add($"Pháp lý: {request.Legal.Trim()}");
        if (!string.IsNullOrWhiteSpace(request.Furniture)) extraDetails.Add($"Nội thất: {request.Furniture.Trim()}");
        if (!string.IsNullOrWhiteSpace(request.Project)) extraDetails.Add($"Dự án: {request.Project.Trim()}");

        if (extraDetails.Count > 0 && !desc.Contains("[Thông tin chi tiết]:", StringComparison.OrdinalIgnoreCase) && !desc.Contains("Loại BĐS:", StringComparison.OrdinalIgnoreCase))
        {
            desc = desc + (string.IsNullOrWhiteSpace(desc) ? "" : "\n\n") + "[Thông tin chi tiết]: " + string.Join(" • ", extraDetails);
        }

        if (desc.Length > 2000)
            return BadRequest(new { message = $"Nội dung mô tả chi tiết (kèm thông tin bổ sung) không được vượt quá 2.000 ký tự (hiện tại {desc.Length} ký tự)." });

        // Đăng tin tiêu chuẩn miễn phí; người dùng dùng chức năng Đẩy tin / Hẹn đẩy để đưa tin lên đầu danh sách
        int vipTier = 0;
        bool isVipRequested = false;
        DateTime? priorityTime = null;

        DateTime? scheduledAtUtc = null;
        if (request.ScheduledAt.HasValue)
        {
            var nowCheckPkg = DateTime.UtcNow;
            var activeCreatePkg = (user.PackageExpiresAt.HasValue && user.PackageExpiresAt.Value <= nowCheckPkg)
                ? "Thành viên thường"
                : user.CurrentPackage;
            if (!SupportsSchedulePackage(activeCreatePkg))
            {
                return StatusCode(403, new
                {
                    code = "SCHEDULE_PACKAGE_REQUIRED",
                    currentPackage = activeCreatePkg ?? "Thành viên thường",
                    requiredPackage = "Hội viên Cơ bản",
                    message = "Tính năng Hẹn giờ công khai tin chỉ áp dụng cho tài khoản có Gói Hội viên (Cơ bản, Tiêu chuẩn hoặc Cao cấp) còn hiệu lực. Thành viên thường vui lòng chọn 'Đăng ngay sau khi Quản trị viên duyệt' hoặc nâng cấp Gói Hội viên!"
                });
            }

            var schedUtc = request.ScheduledAt.Value.Kind == DateTimeKind.Utc
                ? request.ScheduledAt.Value
                : request.ScheduledAt.Value.ToUniversalTime();
            if (schedUtc <= DateTime.UtcNow.AddMinutes(-2))
                return BadRequest(new { message = "Thời gian hẹn giờ đăng tin phải từ thời điểm hiện tại trở đi." });
            scheduledAtUtc = schedUtc;
        }

        int rawDisplayDays = request.DisplayDays ?? 15;
        int displayDays = rawDisplayDays <= 0 ? 0 : Math.Clamp(rawDisplayDays, 1, 3650);
        DateTime? expiresAtUtc = null;
        if (request.CustomExpiresAt.HasValue)
        {
            var expUtc = request.CustomExpiresAt.Value.Kind == DateTimeKind.Utc
                ? request.CustomExpiresAt.Value
                : request.CustomExpiresAt.Value.ToUniversalTime();
            var refStart = scheduledAtUtc ?? DateTime.UtcNow;
            if (expUtc <= refStart.AddMinutes(1))
                return BadRequest(new { message = "Thời gian kết thúc (gỡ tin) phải lớn hơn thời điểm bắt đầu hiển thị." });
            if ((expUtc - refStart).TotalDays > 3650)
                return BadRequest(new { message = "Thời gian hiển thị tối đa không được vượt quá 10 năm (3.650 ngày)." });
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
        // Kiểm tra xác thực, tồn tại, quyền sở hữu, khóa tài khoản, KYC và trạng thái đóng TRƯỚC khi validate dữ liệu (fail-closed)
        var userId = GetCurrentUserId();
        if (!userId.HasValue)
            return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ" });

        var listing = await _context.Listings.FindAsync(id);
        if (listing == null)
            return NotFound(new { message = "Không tìm thấy tin đăng" });

        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null)
            return Unauthorized(new { message = "Không tìm thấy thông tin tài khoản người dùng" });
        if (!user.IsActive)
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể chỉnh sửa tin đăng." });

        // CHỈ NGƯỜI ĐĂNG TIN (CHỦ SỞ HỮU TIN ĐĂNG) MỚI ĐƯỢC PHÉP CHỈNH SỬA
        if (listing.OwnerId != userId.Value)
        {
            return StatusCode(403, new { 
                message = "Chỉ người đăng tin mới có quyền chỉnh sửa tin đăng này. Quản trị viên chỉ thực hiện kiểm duyệt hoặc xóa tin vi phạm." 
            });
        }

        // Bắt buộc KYC giống hàm Create (tránh tài khoản bị thu hồi/từ chối KYC sửa gửi duyệt lại)
        if (!IsKycApproved(user))
        {
            return StatusCode(403, new
            {
                code = "KYC_REQUIRED",
                message = "Tài khoản chưa hoàn tất xác minh danh tính (KYC) hoặc đã bị thu hồi xác minh nên không thể chỉnh sửa gửi duyệt tin đăng."
            });
        }

        // Chặn chỉnh sửa tin đã chốt giao dịch hoặc ngừng hiển thị
        if (listing.Status == ListingStatus.Sold || listing.Status == ListingStatus.Rented || listing.Status == ListingStatus.Closed)
        {
            return BadRequest(new
            {
                code = "LISTING_CLOSED",
                message = "Tin đăng này đã chốt giao dịch hoặc ngừng hiển thị nên không thể chỉnh sửa."
            });
        }

        // Hỗ trợ nhận ảnh từ mảng images hoặc chuỗi imageUrls giống hàm Create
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

        // 4. Kiểm tra Địa chỉ chi tiết (số nhà, tên đường/dự án)
        if (string.IsNullOrWhiteSpace(request.Address))
            return BadRequest(new { message = "Vui lòng nhập Địa chỉ chi tiết (số nhà, tên đường/khu phố/dự án) để định danh chính xác bất động sản." });
        if (request.Address.Trim().Length > 500)
            return BadRequest(new { message = "Địa chỉ chi tiết không được vượt quá 500 ký tự." });

        // 5. Kiểm tra Mức giá (số nguyên >= 1.000.000 VNĐ)
        if (request.Price < 1000000 || request.Price % 1 != 0)
            return BadRequest(new { message = "Mức giá phải là số nguyên tối thiểu từ 1.000.000 VNĐ trở lên." });

        // 6. Kiểm tra Diện tích (số > 0 m²)
        if (request.Area <= 0)
            return BadRequest(new { message = "Diện tích bất động sản bắt buộc phải lớn hơn 0 m²." });

        // 7. Kiểm tra Mô tả chi tiết (tối thiểu 30 ký tự)
        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length < 30)
            return BadRequest(new { message = "Nội dung mô tả chi tiết bắt buộc phải có tối thiểu 30 ký tự để cung cấp đủ thông tin cho người xem." });

        // 8. BẮT BUỘC PHẢI CÓ ÍT NHẤT 1 HÌNH ẢNH THỰC TẾ (chặn chuỗi chỉ có dấu phẩy/khoảng trắng & URL scheme không an toàn) & KIỂM TRA ĐỘ DÀI
        var cleanedUpdateImages = (request.ImageUrls ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (cleanedUpdateImages.Count == 0)
            return BadRequest(new { message = "Vui lòng tải lên ít nhất 1 hình ảnh thực tế của bất động sản. Tin đăng bắt buộc phải có ảnh!" });
        if (cleanedUpdateImages.Any(u => !IsSafeImageUrl(u)))
            return BadRequest(new { message = "Đường dẫn hình ảnh không hợp lệ (chỉ chấp nhận ảnh tải lên hệ thống hoặc đường dẫn http/https)." });
        request.ImageUrls = string.Join(",", cleanedUpdateImages);
        if (request.ImageUrls.Length > 1000)
            return BadRequest(new { message = "Danh sách đường dẫn hình ảnh vượt quá giới hạn tối đa (1.000 ký tự). Vui lòng giảm bớt số lượng ảnh!" });

        // Đồng bộ kiểm tra quyền môi giới giống hàm Create (cả Role.Agent và Role.Broker)
        bool isAgent = user.Role.HasFlag(Role.Agent) || user.Role.HasFlag(Role.Broker);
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

        // Sinh mã PropertyFingerprint định danh thực thể BĐS (dùng chung cho cả Bán và Thuê)
        var fingerprint = PropertyFingerprintHelper.GenerateFingerprint(
            request.City, 
            request.District, 
            request.Address, 
            request.Area, 
            request.Bedrooms);

        // Chống trùng lặp cùng 1 tài khoản (OwnerId) và cùng loại (Type) - trừ chính tin hiện tại và loại trừ tin đã hết hạn.
        // Chặn cả trường hợp tin Rejected/Expired được sửa gửi duyệt lại thành Pending
        // trong khi tài khoản đã có sẵn một tin Pending hoặc Approved còn hạn trùng PropertyFingerprint & Type.
        var nowUtc = DateTime.UtcNow;
        var ownOtherActiveCandidates = await _context.Listings
            .Where(l => l.Id != id
                     && l.OwnerId == userId.Value
                     && l.Type == pType
                     && (l.Status == ListingStatus.Approved || l.Status == ListingStatus.Pending)
                     && (l.ExpiresAt == null || l.ExpiresAt > nowUtc))
            .Select(l => new { l.Id, l.PropertyFingerprint, l.City, l.District, l.Address, l.Area, l.Bedrooms })
            .ToListAsync();

        var duplicateOwnListing = ownOtherActiveCandidates.FirstOrDefault(l =>
            l.PropertyFingerprint == fingerprint
            || PropertyFingerprintHelper.GenerateFingerprint(l.City, l.District, l.Address, l.Area, l.Bedrooms) == fingerprint);

        if (duplicateOwnListing != null)
        {
            var typeLabel = pType == PropertyType.Sale ? "Bán" : "Cho thuê";
            var duplicateMsg = (listing.Status == ListingStatus.Rejected || listing.Status == ListingStatus.Expired)
                ? $"Không thể gửi duyệt lại tin vì tài khoản đã có tin đăng {typeLabel} (#BDS-{duplicateOwnListing.Id}) đang chờ duyệt hoặc hiển thị cho cùng bất động sản này."
                : $"Bạn đã có một tin đăng {typeLabel} (#BDS-{duplicateOwnListing.Id}) đang hoạt động cho bất động sản này. Vui lòng cập nhật hoặc đẩy tin cũ thay vì đăng trùng.";
            return BadRequest(new { message = duplicateMsg });
        }

        // Lưu lại cấu hình thời hạn & hẹn giờ cũ trước khi cập nhật để tránh lỗi tự động gia hạn miễn phí
        int oldDisplayDays = listing.DisplayDays;
        DateTime? oldExpiresAt = listing.ExpiresAt;
        DateTime? oldScheduledAt = listing.ScheduledAt;
        bool hadFutureSchedule = oldScheduledAt.HasValue && oldScheduledAt.Value > nowUtc;
        bool wasExpiredOrRejected = listing.Status == ListingStatus.Expired
            || listing.Status == ListingStatus.Rejected
            || (oldExpiresAt.HasValue && oldExpiresAt.Value <= nowUtc);

        DateTime? scheduledAtUtc = hadFutureSchedule ? oldScheduledAt : null;
        bool scheduleChanged = false;
        if (request.ScheduledAt.HasValue)
        {
            var newSchedUtc = request.ScheduledAt.Value.Kind == DateTimeKind.Utc
                ? request.ScheduledAt.Value
                : request.ScheduledAt.Value.ToUniversalTime();

            // Nếu client gửi lại đúng mốc ScheduledAt cũ vốn đã qua (tin đã tự đăng công khai từ trước), bỏ qua thay vì báo lỗi quá khứ
            bool echoingPastSchedule = oldScheduledAt.HasValue
                && oldScheduledAt.Value <= nowUtc
                && Math.Abs((oldScheduledAt.Value - newSchedUtc).TotalSeconds) < 60;

            if (echoingPastSchedule)
            {
                scheduledAtUtc = null;
                scheduleChanged = false;
            }
            else
            {
                if (newSchedUtc <= nowUtc.AddMinutes(-2))
                    return BadRequest(new { message = "Thời gian hẹn giờ đăng tin phải từ thời điểm hiện tại trở đi." });

                scheduleChanged = !hadFutureSchedule || Math.Abs((oldScheduledAt!.Value - newSchedUtc).TotalSeconds) >= 60;
                if (scheduleChanged)
                {
                    var activeUpdatePkg = (user.PackageExpiresAt.HasValue && user.PackageExpiresAt.Value <= nowUtc)
                        ? "Thành viên thường"
                        : user.CurrentPackage;
                    if (!user.Role.HasFlag(Role.Admin) && !SupportsSchedulePackage(activeUpdatePkg))
                    {
                        return StatusCode(403, new
                        {
                            code = "SCHEDULE_PACKAGE_REQUIRED",
                            currentPackage = activeUpdatePkg ?? "Thành viên thường",
                            requiredPackage = "Hội viên Cơ bản",
                            message = "Tính năng Hẹn giờ công khai tin chỉ áp dụng cho tài khoản có Gói Hội viên (Cơ bản, Tiêu chuẩn hoặc Cao cấp) còn hiệu lực. Vui lòng để trống ô hẹn giờ để đăng ngay hoặc nâng cấp Gói Hội viên!"
                        });
                    }
                }
                scheduledAtUtc = newSchedUtc;
            }
        }
        else if (request.ClearSchedule == true)
        {
            if (hadFutureSchedule)
                scheduleChanged = true;
            scheduledAtUtc = null;
        }

        DateTime? nextExpiresAt = oldExpiresAt;
        int nextDisplayDays = oldDisplayDays;
        if (request.CustomExpiresAt.HasValue)
        {
            var expUtc = request.CustomExpiresAt.Value.Kind == DateTimeKind.Utc
                ? request.CustomExpiresAt.Value
                : request.CustomExpiresAt.Value.ToUniversalTime();
            bool customExpUnchanged = oldExpiresAt.HasValue && Math.Abs((oldExpiresAt.Value - expUtc).TotalSeconds) < 60;
            if (!customExpUnchanged || scheduleChanged)
            {
                var refStart = scheduledAtUtc ?? nowUtc;
                if (expUtc <= refStart.AddMinutes(1))
                    return BadRequest(new { message = "Thời gian kết thúc (gỡ tin) phải lớn hơn thời điểm bắt đầu hiển thị." });
                if ((expUtc - refStart).TotalDays > 3650)
                    return BadRequest(new { message = "Thời gian hiển thị tối đa không được vượt quá 10 năm (3.650 ngày)." });
                nextExpiresAt = expUtc;
                nextDisplayDays = Math.Max(1, (int)Math.Ceiling((expUtc - refStart).TotalDays));
            }
        }
        else if (!request.DisplayDays.HasValue)
        {
            // Frontend (VD: property_detail.html) không gửi trường DisplayDays -> giữ nguyên gói thời hạn và ExpiresAt cũ
            nextDisplayDays = oldDisplayDays;
            if (scheduleChanged && oldDisplayDays > 0)
            {
                nextExpiresAt = (scheduledAtUtc ?? nowUtc).AddDays(oldDisplayDays);
            }
            else if (wasExpiredOrRejected && oldDisplayDays > 0)
            {
                nextExpiresAt = (scheduledAtUtc ?? nowUtc).AddDays(oldDisplayDays);
            }
            else
            {
                nextExpiresAt = oldExpiresAt;
            }
        }
        else if (request.DisplayDays.Value <= 0)
        {
            nextDisplayDays = 0;
            nextExpiresAt = null; // Vĩnh viễn
        }
        else
        {
            int normalizedDays = Math.Clamp(request.DisplayDays.Value, 1, 3650);
            bool displayDaysChanged = normalizedDays != oldDisplayDays;
            if (scheduleChanged || wasExpiredOrRejected || !oldExpiresAt.HasValue)
            {
                nextDisplayDays = normalizedDays;
                nextExpiresAt = (scheduledAtUtc ?? nowUtc).AddDays(normalizedDays);
            }
            else if (displayDaysChanged)
            {
                // Tính từ mốc gốc (oldScheduledAt hoặc CreatedAt) để chặn lỗ hổng đổi qua lại 15 -> 30 -> 15 reset đồng hồ miễn phí
                var baseStart = oldScheduledAt ?? listing.CreatedAt ?? nowUtc;
                var candidateExpiry = baseStart.AddDays(normalizedDays);
                if (candidateExpiry <= nowUtc.AddMinutes(1))
                {
                    return BadRequest(new { message = "Số ngày hiển thị mới nhỏ hơn khoảng thời gian tin đã tồn tại. Vui lòng chọn thời hạn lớn hơn." });
                }
                nextDisplayDays = normalizedDays;
                nextExpiresAt = candidateExpiry;
            }
            else
            {
                nextDisplayDays = oldDisplayDays;
                nextExpiresAt = oldExpiresAt;
            }
        }

        var desc = request.Description?.Trim() ?? "";
        var extraDetails = new List<string>();
        if (!string.IsNullOrWhiteSpace(request.Category)) extraDetails.Add($"Loại BĐS: {request.Category.Trim()}");
        if (!string.IsNullOrWhiteSpace(request.Legal)) extraDetails.Add($"Pháp lý: {request.Legal.Trim()}");
        if (!string.IsNullOrWhiteSpace(request.Furniture)) extraDetails.Add($"Nội thất: {request.Furniture.Trim()}");
        if (!string.IsNullOrWhiteSpace(request.Project)) extraDetails.Add($"Dự án: {request.Project.Trim()}");

        if (extraDetails.Count > 0 && !desc.Contains("[Thông tin chi tiết]:", StringComparison.OrdinalIgnoreCase) && !desc.Contains("Loại BĐS:", StringComparison.OrdinalIgnoreCase))
        {
            desc = desc + (string.IsNullOrWhiteSpace(desc) ? "" : "\n\n") + "[Thông tin chi tiết]: " + string.Join(" • ", extraDetails);
        }

        if (desc.Length > 2000)
            return BadRequest(new { message = $"Nội dung mô tả chi tiết không được vượt quá 2.000 ký tự (hiện tại {desc.Length} ký tự)." });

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

        var oldImageUrls = listing.ImageUrls;
        if (request.ImageUrls != null)
        {
            listing.ImageUrls = request.ImageUrls.Trim();
        }

        listing.Description = desc;
        listing.ScheduledAt = scheduledAtUtc;
        listing.DisplayDays = nextDisplayDays;
        listing.ExpiresAt = nextExpiresAt;

        // Nếu người dùng chỉnh sửa nội dung/giá/địa chỉ của tin (Approved, Rejected, Expired hoặc Hidden),
        // tự động chuyển trạng thái về Chờ duyệt (Pending) để Ban quản trị kiểm duyệt lại trước khi hiển thị ngoài trang chủ.
        if (listing.Status == ListingStatus.Approved || listing.Status == ListingStatus.Rejected || listing.Status == ListingStatus.Expired || listing.Status == ListingStatus.Hidden)
        {
            listing.Status = ListingStatus.Pending;
            listing.RejectReason = null;
        }

        listing.UpdatedAt = nowUtc;

        await _context.SaveChangesAsync();

        // Dọn các file ảnh /uploads/ cũ đã bị gỡ khỏi tin (nếu không còn tin nào khác tham chiếu)
        if (!string.IsNullOrWhiteSpace(oldImageUrls) && !string.Equals(oldImageUrls, listing.ImageUrls, StringComparison.OrdinalIgnoreCase))
        {
            var keptSet = new HashSet<string>(
                (listing.ImageUrls ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                StringComparer.OrdinalIgnoreCase);
            var removedUrls = oldImageUrls
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(u => !keptSet.Contains(u))
                .ToList();
            if (removedUrls.Count > 0)
                await TryDeleteOrphanUploadFilesAsync(string.Join(",", removedUrls));
        }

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

        bool isAdminPublish = IsAdminClaim();
        if (listing.OwnerId != userId.Value && !isAdminPublish)
            return Forbid();
        if (!isAdminPublish)
        {
            var actor = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value);
            if (actor == null || !actor.IsActive)
                return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể công khai tin hẹn giờ." });
        }

        if (listing.Status == ListingStatus.Sold || listing.Status == ListingStatus.Rented || listing.Status == ListingStatus.Closed || listing.Status == ListingStatus.Hidden || listing.Status == ListingStatus.Rejected || listing.Status == ListingStatus.Expired)
        {
            return BadRequest(new { message = "Tin đăng đã đóng, đang ẩn, bị từ chối hoặc hết hạn nên không thể thao tác hủy hẹn giờ." });
        }

        var nowUtc = DateTime.UtcNow;
        if (!listing.ScheduledAt.HasValue || listing.ScheduledAt.Value <= nowUtc)
        {
            return BadRequest(new
            {
                code = "NOT_SCHEDULED",
                message = "Tin đăng này không ở trạng thái hẹn giờ chờ công khai nên không thể dùng tính năng 'Đăng ngay'."
            });
        }

        listing.ScheduledAt = null;
        listing.ExpiresAt = listing.DisplayDays > 0 ? nowUtc.AddDays(listing.DisplayDays) : null;
        listing.UpdatedAt = nowUtc;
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
        if (!isAdmin)
        {
            var actor = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value);
            if (actor == null || !actor.IsActive)
                return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể xóa tin đăng." });
        }

        var deleteReason = (req?.Reason ?? reason ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(deleteReason))
        {
            return BadRequest(new { message = "Vui lòng nhập lý do xóa tin đăng trước khi xác nhận!" });
        }

        var listingTitle = listing.Title;
        var deletedImageUrls = listing.ImageUrls;

        var leads = await _context.Leads.Where(ld => ld.ListingId == id).ToListAsync();
        if (leads.Count > 0) _context.Leads.RemoveRange(leads);

        var reports = await _context.Reports.Where(r => r.ListingId == id).ToListAsync();
        if (reports.Count > 0) _context.Reports.RemoveRange(reports);

        _context.Listings.Remove(listing);
        await _context.SaveChangesAsync();

        // Dọn dẹp các file ảnh upload mồ côi thuộc riêng tin đăng vừa xóa (nếu không còn tin nào khác tham chiếu)
        await TryDeleteOrphanUploadFilesAsync(deletedImageUrls);

        Console.WriteLine($">>> [DELETE LISTING] #{id} ('{listingTitle}') bởi User #{userId} (Admin={isAdmin}) | Lý do: {deleteReason}");
        return Ok(new
        {
            message = $"Đã xóa tin đăng #BDS-{id} thành công. Lý do: {deleteReason}",
            reason = deleteReason
        });
    }

    // 12. Upload hình ảnh (Hỗ trợ upload 1 hoặc nhiều ảnh cùng lúc, tối đa 10 ảnh × 5MB)
    [HttpPost("upload")]
    [Authorize]
    [RequestSizeLimit(55 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 55 * 1024 * 1024)]
    public async Task<IActionResult> UploadImage([FromForm] List<IFormFile>? files, IFormFile? file)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue)
            return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ." });

        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null)
            return Unauthorized(new { message = "Không tìm thấy thông tin tài khoản người dùng." });
        if (!user.IsActive)
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể tải ảnh lên hệ thống." });

        bool canUpload = !user.Role.HasFlag(Role.Admin) && (user.Role.HasFlag(Role.Seller) || user.Role.HasFlag(Role.Landlord) || user.Role.HasFlag(Role.Agent) || user.Role.HasFlag(Role.Broker));
        if (!canUpload)
        {
            return StatusCode(403, new { message = "Chỉ tài khoản có vai trò đăng tin (Người bán, Cho thuê, Môi giới) mới có quyền tải ảnh bất động sản." });
        }

        if (!IsKycApproved(user))
        {
            return StatusCode(403, new
            {
                code = "KYC_REQUIRED",
                message = "Tài khoản cần hoàn tất xác minh danh tính (KYC) trước khi tải lên hình ảnh bất động sản."
            });
        }

        var allFiles = new List<IFormFile>();
        if (files != null && files.Count > 0) allFiles.AddRange(files);
        if (file != null && !allFiles.Contains(file)) allFiles.Add(file);

        if (allFiles.Count == 0)
            return BadRequest(new { message = "Không tìm thấy file tải lên" });

        const int maxFilesPerUpload = 10;
        const long maxFileSizeBytes = 5 * 1024 * 1024; // 5MB / ảnh
        if (allFiles.Count > maxFilesPerUpload)
        {
            return BadRequest(new { message = $"Chỉ được phép tải lên tối đa {maxFilesPerUpload} ảnh trong một lần upload (bạn đã chọn {allFiles.Count} ảnh)." });
        }

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        var validatedFiles = new List<(IFormFile File, string Ext)>();

        // Kiểm tra toàn bộ dung lượng, đuôi tệp và chữ ký đầu file (Magic Bytes) trước khi ghi xuống ổ đĩa
        foreach (var f in allFiles)
        {
            if (f.Length <= 0)
                return BadRequest(new { message = $"File '{f.FileName}' bị rỗng, không thể tải lên." });

            if (f.Length > maxFileSizeBytes)
                return BadRequest(new { message = $"Ảnh '{f.FileName}' vượt quá dung lượng tối đa 5MB cho phép." });

            var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
                return BadRequest(new { message = $"Định dạng file '{f.FileName}' không được hỗ trợ (chỉ nhận JPG, JPEG, PNG, WEBP, GIF)." });

            if (!await HasValidImageSignatureAsync(f, ext))
                return BadRequest(new { message = $"File '{f.FileName}' không phải ảnh hợp lệ (chữ ký Magic Bytes không khớp định dạng {ext}). Đã chặn tệp giả mạo!" });

            validatedFiles.Add((f, ext));
        }

        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        if (!Directory.Exists(uploadsFolder))
            Directory.CreateDirectory(uploadsFolder);

        var urls = new List<string>();
        foreach (var (f, ext) in validatedFiles)
        {
            var uniqueFileName = $"{Guid.NewGuid():N}{ext}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await f.CopyToAsync(stream);
            }
            urls.Add($"/uploads/{uniqueFileName}");
        }

        return Ok(new 
        { 
            url = urls[0], 
            urls = urls, 
            joinedUrls = string.Join(",", urls),
            count = urls.Count,
            message = $"Đã tải lên {urls.Count} hình ảnh thành công" 
        });
    }

    private static bool IsSafeImageUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        var u = url.Trim();
        if (u.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)
            || u.StartsWith("/images/", StringComparison.OrdinalIgnoreCase)
            || u.StartsWith("images/", StringComparison.OrdinalIgnoreCase))
        {
            return !u.Contains("..", StringComparison.Ordinal);
        }
        return Uri.TryCreate(u, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    private static bool IsKycApproved(User user)
    {
        return user.IsVerified && string.Equals(user.KycStatus, "Approved", StringComparison.OrdinalIgnoreCase);
    }

    private static bool NormalizeExpiredPackage(User user, DateTime nowUtc)
    {
        if (user.PackageExpiresAt.HasValue && user.PackageExpiresAt.Value <= nowUtc)
        {
            user.CurrentPackage = "Thành viên thường";
            user.PackageExpiresAt = null;
            return true;
        }
        return false;
    }

    private Task<User?> LoadUserForUpdateAsync(int userId)
    {
        return _context.Users
            .FromSqlInterpolated($"SELECT * FROM Users WITH (UPDLOCK, ROWLOCK) WHERE Id = {userId}")
            .FirstOrDefaultAsync();
    }

    private async Task TryDeleteOrphanUploadFilesAsync(string? imageUrls)
    {
        if (string.IsNullOrWhiteSpace(imageUrls)) return;
        var localUploads = imageUrls
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(u => u.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase) && !u.Contains("..", StringComparison.Ordinal))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (localUploads.Count == 0) return;

        var uploadsRoot = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads"));
        foreach (var url in localUploads)
        {
            var stillUsed = await _context.Listings.AsNoTracking()
                .AnyAsync(l => l.ImageUrls != null && l.ImageUrls.Contains(url));
            if (stillUsed) continue;

            var relName = url["/uploads/".Length..].TrimStart('/', '\\');
            if (string.IsNullOrWhiteSpace(relName) || relName.Contains('/') || relName.Contains('\\')) continue;

            var fullPath = Path.GetFullPath(Path.Combine(uploadsRoot, relName));
            if (fullPath.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(fullPath))
            {
                try { System.IO.File.Delete(fullPath); } catch { }
            }
        }
    }

    private static int GetPackageRank(string? currentPackage)
    {
        if (string.IsNullOrWhiteSpace(currentPackage)) return 0;
        if (currentPackage.Contains("Cao cấp", StringComparison.OrdinalIgnoreCase)) return 3;
        if (currentPackage.Contains("Tiêu chuẩn", StringComparison.OrdinalIgnoreCase)) return 2;
        if (currentPackage.Contains("Cơ bản", StringComparison.OrdinalIgnoreCase)) return 1;
        return 0;
    }

    private static bool SupportsSchedulePackage(string? currentPackage) => GetPackageRank(currentPackage) >= 1;
    private static bool SupportsBulkPushPackage(string? currentPackage) => GetPackageRank(currentPackage) >= 1;
    private static bool SupportsAutoPushPackage(string? currentPackage) => GetPackageRank(currentPackage) >= 2;
    private static int GetMaxAutoPushPerDay(string? currentPackage, bool isAdmin) => (isAdmin || GetPackageRank(currentPackage) >= 3) ? 4 : 2;
    private static bool SupportsMarketTrendsPackage(string? currentPackage) => GetPackageRank(currentPackage) >= 3;

    private static async Task<bool> HasValidImageSignatureAsync(IFormFile file, string ext)
    {
        var header = new byte[12];
        int bytesRead = 0;
        await using (var stream = file.OpenReadStream())
        {
            while (bytesRead < header.Length)
            {
                int read = await stream.ReadAsync(header.AsMemory(bytesRead, header.Length - bytesRead));
                if (read == 0) break;
                bytesRead += read;
            }
        }

        return ext switch
        {
            ".jpg" or ".jpeg" => bytesRead >= 3
                && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => bytesRead >= 4
                && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".gif" => bytesRead >= 6
                && header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x38
                && (header[4] == 0x37 || header[4] == 0x39) && header[5] == 0x61,
            ".webp" => bytesRead >= 12
                && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            _ => false
        };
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
            VipExpiresAt = l.VipExpiresAt,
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
            VipExpiresAt = ResolveVipRank(l) > 0 ? l.VipExpiresAt : null,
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
                // Sắp xếp 2 hạng gọn: ưu tiên Tin Nổi bật / VIP (VipTier = 1) rồi đến thời điểm đẩy/tạo mới nhất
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

        // Sắp xếp danh sách đại diện:
        // - Mặc định ("priority"): Tin Nổi bật / VIP (VipTier = 1) lên trên Tin Thường (0), trong từng hạng xếp theo PriorityTime ?? CreatedAt DESC
        // - "newest": thuần theo ngày tạo CreatedAt DESC (tin vừa đăng & mới duyệt luôn đứng #1)
        IEnumerable<ListingGroupWrapper> sorted = (sortBy?.ToLower()) switch
        {
            "price_asc" => representativeList.OrderBy(x => x.Primary.Price).ThenByDescending(x => x.Primary.Id),
            "price_desc" => representativeList.OrderByDescending(x => x.Primary.Price).ThenByDescending(x => x.Primary.Id),
            "area_desc" => representativeList.OrderByDescending(x => x.Primary.Area ?? 0).ThenByDescending(x => x.Primary.Id),
            "newest" => representativeList.OrderByDescending(x => x.Primary.CreatedAt ?? DateTime.MinValue).ThenByDescending(x => x.Primary.Id),
            "views_desc" => representativeList.OrderByDescending(x => x.Primary.ViewCount ?? 0).ThenByDescending(x => x.Primary.Id),
            _ => representativeList
                .OrderByDescending(x => ResolveVipRank(x.Primary))
                .ThenByDescending(x => x.Primary.PriorityTime ?? x.Primary.CreatedAt ?? DateTime.MinValue)
                .ThenByDescending(x => x.Primary.Id)
        };

        return sorted.Select(x => MapToListingDto(x.Primary, x.TotalProviders, x.MinPrice, x.MaxPrice)).ToList();
    }

    private static int ResolveVipRank(Listing l)
    {
        if (l.VipTier <= 0 && l.IsVip != true) return 0;
        if (l.VipExpiresAt.HasValue && l.VipExpiresAt.Value <= DateTime.UtcNow) return 0;
        return 1; // 1 = Tin Nổi bật / VIP, 0 = Tin Thường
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
    public int? DisplayDays { get; set; }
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
