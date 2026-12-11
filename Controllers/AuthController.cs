using Microsoft.AspNetCore.Mvc;
using Batdongsancode.DTOs.Auth;
using Batdongsancode.Models;
using Batdongsancode.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace Batdongsancode.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;

    public AuthController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var result = await _userService.RegisterAsync(request);
        if (!result.Success)
            return BadRequest(new { result.Message });
        return Ok(new { result.Message });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var authResult = await _userService.AuthenticateAsync(request);
        if (!authResult.Success)
            return Unauthorized(new { authResult.Message });
        return Ok(authResult.Response);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me([FromServices] Batdongsancode.Data.AppDbContext context)
    {
        var subClaim = User.FindFirst("sub")?.Value 
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(subClaim) || !int.TryParse(subClaim, out var userId))
            return Unauthorized();

        var user = await context.Users.FindAsync(userId);
        if (user == null)
            return NotFound();
        if (!user.IsActive)
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa." });
        if (user.PackageExpiresAt.HasValue && user.PackageExpiresAt.Value <= DateTime.UtcNow)
        {
            user.CurrentPackage = "Thành viên thường";
            user.PackageExpiresAt = null;
            await context.SaveChangesAsync();
        }
        return Ok(new 
        { 
            user.Id, 
            user.Email, 
            user.FullName, 
            user.AvatarUrl,
            Role = user.Role.ToString(),
            user.IsVerified,
            user.KycStatus,
            user.Phone,
            user.PhoneVerified,
            user.Bio,
            user.SocialLinks,
            user.Gender,
            user.Nationality,
            user.Location,
            user.TaxCode,
            user.TaxType,
            user.PendingRoles,
            user.KycRejectReason,
            user.RemainingPushes,
            user.CurrentPackage,
            user.PackageExpiresAt,
            user.WalletBalance,
            user.PromoBalance,
            TotalBalance = user.WalletBalance + user.PromoBalance,
            VirtualAccountNumber = $"BDSVN{user.Id:D8}"
        });
    }

    // Quản lý người dùng dành riêng cho Admin
    [HttpGet("users")]
    [Authorize]
    public async Task<IActionResult> GetAllUsers([FromServices] Batdongsancode.Data.AppDbContext context)
    {
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value 
                ?? User.FindFirst("role")?.Value;
        bool isAdmin = role != null && role.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase));
        if (!isAdmin)
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền xem danh sách người dùng" });

        var users = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
            context.Users.OrderByDescending(u => u.CreatedAt)
        );

        return Ok(users.Select(u => new
        {
            u.Id,
            u.Email,
            u.FullName,
            Role = u.Role.ToString(),
            u.CurrentPackage,
            u.RemainingPushes,
            u.WalletBalance,
            u.PromoBalance,
            u.IsActive,
            u.IsVerified,
            u.KycStatus,
            u.Phone,
            u.TaxCode,
            u.CreatedAt
        }));
    }

    // [ADMIN] Khóa / Mở khóa tài khoản người dùng (IsActive) — chặn tự khóa chính mình hoặc khóa Admin khác
    [HttpPut("users/{id}/toggle-active")]
    [Authorize]
    public async Task<IActionResult> ToggleUserActive(int id, [FromServices] Batdongsancode.Data.AppDbContext context)
    {
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
                ?? User.FindFirst("role")?.Value;
        bool isAdmin = role != null && role.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase));
        if (!isAdmin)
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền khóa hoặc mở khóa tài khoản." });

        var subClaim = User.FindFirst("sub")?.Value
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(subClaim, out var callerId) && callerId == id)
            return BadRequest(new { message = "Bạn không thể tự khóa tài khoản Quản trị viên đang đăng nhập." });

        var targetUser = await context.Users.FindAsync(id);
        if (targetUser == null)
            return NotFound(new { message = "Không tìm thấy tài khoản người dùng." });

        if (targetUser.Role.HasFlag(Role.Admin))
            return BadRequest(new { message = "Không thể khóa tài khoản có quyền Quản trị viên." });

        targetUser.IsActive = !targetUser.IsActive;
        await context.SaveChangesAsync();

        var stateText = targetUser.IsActive ? "Mở khóa (Hoạt động)" : "Tạm khóa";
        return Ok(new
        {
            success = true,
            id = targetUser.Id,
            isActive = targetUser.IsActive,
            message = $"Đã chuyển tài khoản '{targetUser.FullName}' sang trạng thái: {stateText}."
        });
    }

    // Xem trang cá nhân công khai tối giản của người dùng khác (hợp tác, tra cứu chính chủ/môi giới)
    [HttpGet("public-profile/{id}")]
    public async Task<IActionResult> GetPublicProfile(int id, [FromServices] Batdongsancode.Data.AppDbContext context)
    {
        var user = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(
            context.Users.Where(u => u.Id == id && u.IsActive));
        if (user == null || user.Role.HasFlag(Role.Admin))
            return NotFound(new { message = "Không tìm thấy hồ sơ người dùng này." });

        var nowUtc = DateTime.UtcNow;
        var rawListings = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
            context.Listings
                .Where(l => l.OwnerId == id
                         && (
                                (l.Status == ListingStatus.Approved
                                 && (l.ScheduledAt == null || l.ScheduledAt <= nowUtc)
                                 && (l.ExpiresAt == null || l.ExpiresAt > nowUtc))
                             || l.Status == ListingStatus.Sold
                             || l.Status == ListingStatus.Rented
                             || l.Status == ListingStatus.Closed
                            ))
                .Select(l => new
                {
                    l.Id,
                    l.Title,
                    l.Price,
                    l.Area,
                    l.City,
                    l.District,
                    l.ImageUrls,
                    l.Type,
                    l.Status,
                    l.IsVip,
                    l.VipTier,
                    l.VipExpiresAt,
                    l.PriorityTime,
                    l.CreatedAt
                })
        );

        var listings = rawListings
            .Select(l =>
            {
                bool activeVip = l.Status == ListingStatus.Approved
                    && (l.VipTier > 0 || l.IsVip == true)
                    && (!l.VipExpiresAt.HasValue || l.VipExpiresAt.Value > nowUtc);
                return new
                {
                    l.Id,
                    l.Title,
                    l.Price,
                    l.Area,
                    l.City,
                    l.District,
                    l.ImageUrls,
                    Type = l.Type.ToString(),
                    Status = l.Status.ToString(),
                    IsVip = activeVip,
                    VipTier = activeVip ? 1 : 0,
                    VipExpiresAt = activeVip ? l.VipExpiresAt : null,
                    l.PriorityTime,
                    l.CreatedAt,
                    SortStatus = l.Status == ListingStatus.Approved ? 0 : 1
                };
            })
            .OrderBy(l => l.SortStatus)
            .ThenByDescending(l => l.VipTier)
            .ThenByDescending(l => l.PriorityTime ?? l.CreatedAt ?? DateTime.MinValue)
            .Select(l => new
            {
                l.Id,
                l.Title,
                l.Price,
                l.Area,
                l.City,
                l.District,
                l.ImageUrls,
                l.Type,
                l.Status,
                l.IsVip,
                l.VipTier,
                l.VipExpiresAt,
                l.CreatedAt
            })
            .ToList();

        return Ok(new
        {
            user.Id,
            user.FullName,
            user.AvatarUrl,
            Role = user.Role.ToString(),
            user.IsVerified,
            user.Phone,
            user.PhoneVerified,
            user.Bio,
            user.SocialLinks,
            user.Gender,
            user.Nationality,
            user.Location,
            BrokerLicenseNumber = user.IsVerified ? user.BrokerLicenseNumber : null,
            TaxCode = user.IsVerified ? user.TaxCode : null,
            user.CreatedAt,
            ListingCount = listings.Count,
            Listings = listings
        });
    }

    // Chỉnh sửa thông tin cá nhân (Họ tên, SĐT, Giới thiệu, MXH, Giới tính, Quốc tịch, Nơi ở, Đổi mật khẩu)
    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request, [FromServices] Batdongsancode.Data.AppDbContext context)
    {
        var subClaim = User.FindFirst("sub")?.Value 
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(subClaim) || !int.TryParse(subClaim, out var userId))
            return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ" });

        var user = await context.Users.FindAsync(userId);
        if (user == null)
            return NotFound(new { message = "Không tìm thấy tài khoản người dùng" });
        if (!user.IsActive)
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể cập nhật hồ sơ." });

        if (!string.IsNullOrWhiteSpace(request.FullName))
            user.FullName = request.FullName.Trim();

        if (request.AvatarUrl != null)
        {
            var trimmedAvatar = request.AvatarUrl.Trim();
            if (!string.IsNullOrEmpty(trimmedAvatar) && !IsSafeAvatarUrl(trimmedAvatar))
                return BadRequest(new { message = "Đường dẫn ảnh đại diện không hợp lệ." });
            user.AvatarUrl = string.IsNullOrEmpty(trimmedAvatar) ? null : trimmedAvatar;
        }

        if (request.Phone != null)
            user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();

        if (request.Bio != null)
            user.Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim();

        if (request.SocialLinks != null)
            user.SocialLinks = string.IsNullOrWhiteSpace(request.SocialLinks) ? null : request.SocialLinks.Trim();

        if (request.Gender != null)
            user.Gender = string.IsNullOrWhiteSpace(request.Gender) ? null : request.Gender.Trim();

        if (request.Nationality != null)
            user.Nationality = string.IsNullOrWhiteSpace(request.Nationality) ? null : request.Nationality.Trim();

        if (request.Location != null)
            user.Location = string.IsNullOrWhiteSpace(request.Location) ? null : request.Location.Trim();

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            if (request.NewPassword.Trim().Length < 6)
                return BadRequest(new { message = "Mật khẩu mới phải có tối thiểu 6 ký tự" });

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword.Trim());
        }

        await context.SaveChangesAsync();
        return Ok(new 
        { 
            message = "Cập nhật thông tin cá nhân thành công!", 
            user = new {
                user.Id, user.Email, user.FullName, user.AvatarUrl,
                user.Phone, user.Bio, user.SocialLinks, user.Gender, user.Nationality, user.Location,
                Role = user.Role.ToString()
            } 
        });
    }

    // Upload ảnh đại diện cá nhân (Hỗ trợ tất cả vai trò: Buyer, Seller, Landlord, Agent, Admin)
    [HttpPost("avatar")]
    [Authorize]
    public async Task<IActionResult> UploadAvatar(IFormFile? file, [FromServices] Batdongsancode.Data.AppDbContext context, [FromServices] Microsoft.AspNetCore.Hosting.IWebHostEnvironment env)
    {
        var subClaim = User.FindFirst("sub")?.Value 
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(subClaim) || !int.TryParse(subClaim, out var userId))
            return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ" });

        var user = await context.Users.FindAsync(userId);
        if (user == null)
            return NotFound(new { message = "Không tìm thấy người dùng" });
        if (!user.IsActive)
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể đổi ảnh đại diện." });

        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Vui lòng chọn file hình ảnh hợp lệ" });

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        var ext = System.IO.Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(ext))
            return BadRequest(new { message = "Chỉ chấp nhận file ảnh (.jpg, .jpeg, .png, .webp, .gif)" });

        if (file.Length > 5 * 1024 * 1024)
            return BadRequest(new { message = "Dung lượng ảnh đại diện không được vượt quá 5MB" });

        if (!await HasValidAvatarSignatureAsync(file, ext))
            return BadRequest(new { message = $"Tệp tải lên không phải ảnh hợp lệ (chữ ký Magic Bytes không khớp định dạng {ext})." });

        var webRoot = env.WebRootPath ?? System.IO.Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var uploadsDir = System.IO.Path.Combine(webRoot, "uploads", "avatars");
        if (!System.IO.Directory.Exists(uploadsDir))
            System.IO.Directory.CreateDirectory(uploadsDir);

        var oldAvatarUrl = user.AvatarUrl;
        var fileName = $"avatar_{userId}_{DateTime.UtcNow.Ticks}{ext}";
        var filePath = System.IO.Path.Combine(uploadsDir, fileName);

        using (var stream = new System.IO.FileStream(filePath, System.IO.FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var avatarUrl = $"/uploads/avatars/{fileName}";
        user.AvatarUrl = avatarUrl;
        await context.SaveChangesAsync();

        // Dọn file avatar cũ trên ổ đĩa nếu thuộc thư mục /uploads/avatars/
        if (!string.IsNullOrWhiteSpace(oldAvatarUrl)
            && oldAvatarUrl.StartsWith("/uploads/avatars/", StringComparison.OrdinalIgnoreCase)
            && !oldAvatarUrl.Contains("..", StringComparison.Ordinal))
        {
            var oldName = oldAvatarUrl["/uploads/avatars/".Length..].TrimStart('/', '\\');
            if (!string.IsNullOrWhiteSpace(oldName) && !oldName.Contains('/') && !oldName.Contains('\\'))
            {
                var oldFullPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(uploadsDir, oldName));
                var rootFull = System.IO.Path.GetFullPath(uploadsDir);
                if (oldFullPath.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(oldFullPath))
                {
                    try { System.IO.File.Delete(oldFullPath); } catch { }
                }
            }
        }

        return Ok(new 
        { 
            message = "Cập nhật ảnh đại diện thành công!", 
            avatarUrl = avatarUrl 
        });
    }

    // Nâng cấp / Kích hoạt vai trò (Ví dụ Người mua muốn mở quyền Đăng bán mà không cần tạo email mới)
    [HttpPost("upgrade-role")]
    [Authorize]
    public async Task<IActionResult> UpgradeRole([FromBody] UpgradeRoleRequest request, [FromServices] Batdongsancode.Data.AppDbContext context, [FromServices] IConfiguration config)
    {
        var subClaim = User.FindFirst("sub")?.Value 
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(subClaim) || !int.TryParse(subClaim, out var userId))
            return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ" });

        var user = await context.Users.FindAsync(userId);
        if (user == null)
            return NotFound(new { message = "Không tìm thấy tài khoản người dùng" });
        if (!user.IsActive)
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể chuyển đổi vai trò." });

        if (user.Role.HasFlag(Role.Admin))
        {
            return BadRequest(new { message = "Tài khoản Quản trị viên hệ thống có vai trò cố định, không thể chuyển đổi sang vai trò người dùng thường." });
        }

        Role targetRole = Role.None;
        List<string> selectedRoles = new List<string>();

        if (request.TargetRoles != null && request.TargetRoles.Count > 0)
        {
            foreach (var rawR in request.TargetRoles)
            {
                var r = (rawR ?? "").Trim();
                if (string.IsNullOrEmpty(r) || int.TryParse(r, out _) || !Enum.TryParse<Role>(r, true, out var parsedRole)
                    || parsedRole.HasFlag(Role.Admin) || parsedRole.HasFlag(Role.Agency) || parsedRole == Role.None)
                {
                    return BadRequest(new { message = "Vai trò nâng cấp không hợp lệ hoặc không được phép tự cấp quyền Quản trị." });
                }
                if (!selectedRoles.Contains(parsedRole.ToString(), StringComparer.OrdinalIgnoreCase))
                    selectedRoles.Add(parsedRole.ToString());
                targetRole |= parsedRole;
            }
        }
        else
        {
            var targetRoleStr = string.IsNullOrWhiteSpace(request.TargetRole) ? "Seller" : request.TargetRole.Trim();
            if (int.TryParse(targetRoleStr, out _) || !Enum.TryParse<Role>(targetRoleStr, true, out targetRole) || targetRole.HasFlag(Role.Admin) || targetRole.HasFlag(Role.Agency) || targetRole == Role.None)
            {
                return BadRequest(new { message = "Vai trò nâng cấp không hợp lệ." });
            }
            selectedRoles.Add(targetRole.ToString());
        }

        if (targetRole == Role.None)
            return BadRequest(new { message = "Vui lòng chọn ít nhất một vai trò hợp lệ." });

        bool wantsPostingRole = selectedRoles.Any(r => 
            r.Equals("Seller", StringComparison.OrdinalIgnoreCase) || 
            r.Equals("Landlord", StringComparison.OrdinalIgnoreCase) || 
            r.Equals("Agent", StringComparison.OrdinalIgnoreCase));

        // 1. Phân quyền: Chuyển tự do giữa Người mua (Buyer) và Người thuê (Tenant) - Trải nghiệm 1-click
        if (!wantsPostingRole)
        {
            user.Role = targetRole;
            await context.SaveChangesAsync();

            var newToken = Batdongsancode.Helpers.JwtHelper.GenerateToken(user, config);
            var labelParts = new List<string>();
            var roleSetLower = new HashSet<string>(selectedRoles, StringComparer.OrdinalIgnoreCase);
            if (roleSetLower.Contains("Buyer")) labelParts.Add("Người mua");
            if (roleSetLower.Contains("Tenant")) labelParts.Add("Người thuê");

            string friendlyName = labelParts.Count > 0 ? string.Join(" & ", labelParts) : targetRole.ToString();

            return Ok(new
            {
                success = true,
                requiresKyc = false,
                message = $"Đã cập nhật vai trò thành '{friendlyName}' thành công!",
                user = new { user.Id, user.Email, user.FullName, Role = user.Role.ToString(), user.IsVerified, user.KycStatus },
                roles = selectedRoles,
                roleLabel = friendlyName,
                accessToken = newToken,
                token = newToken
            });
        }

        // 2. Vai trò Người bán, Cho thuê, Môi giới: Bắt buộc xác thực danh tính (KYC) trước khi cấp quyền Đăng tin
        if (!user.IsVerified || !string.Equals(user.KycStatus, "Approved", StringComparison.OrdinalIgnoreCase))
        {
            var postingRoles = selectedRoles.Where(r => 
                r.Equals("Seller", StringComparison.OrdinalIgnoreCase) || 
                r.Equals("Landlord", StringComparison.OrdinalIgnoreCase) || 
                r.Equals("Agent", StringComparison.OrdinalIgnoreCase)).ToList();

            user.PendingRoles = string.Join(",", postingRoles);
            await context.SaveChangesAsync();

            var postingRoleNames = new List<string>();
            if (postingRoles.Any(r => r.Equals("Seller", StringComparison.OrdinalIgnoreCase))) postingRoleNames.Add("Người bán (Chủ nhà)");
            if (postingRoles.Any(r => r.Equals("Landlord", StringComparison.OrdinalIgnoreCase))) postingRoleNames.Add("Người cho thuê");
            if (postingRoles.Any(r => r.Equals("Agent", StringComparison.OrdinalIgnoreCase))) postingRoleNames.Add("Môi giới chuyên nghiệp");

            string roleNamesStr = string.Join(", ", postingRoleNames);

            return Ok(new
            {
                success = false,
                requiresKyc = true,
                kycStatus = user.KycStatus,
                pendingRoles = postingRoles,
                phone = user.Phone,
                phoneVerified = user.PhoneVerified,
                rejectReason = user.KycRejectReason,
                message = $"Vai trò [{roleNamesStr}] có quyền Đăng tin BĐS nên bắt buộc phải Xác minh danh tính (KYC) CCCD & SĐT trước khi mở khóa tính năng Đăng tin."
            });
        }

        // 3. Nếu tài khoản ĐÃ ĐƯỢC XÁC MINH KYC từ trước: Kích hoạt vai trò đăng tin
        user.Role = targetRole;
        bool canPost = targetRole.HasFlag(Role.Seller) || targetRole.HasFlag(Role.Landlord) || targetRole.HasFlag(Role.Agent) || targetRole.HasFlag(Role.Broker) || targetRole.HasFlag(Role.Admin);
        if (canPost && !user.HasReceivedStarterPushes)
        {
            if (user.RemainingPushes < 5)
            {
                user.RemainingPushes = 5; // Chỉ cấp 5 lượt khởi tạo DUY NHẤT 1 lần cho mỗi tài khoản (chống cày lượt khi đổi vai trò)
            }
            user.HasReceivedStarterPushes = true;
        }
        await context.SaveChangesAsync();

        // Tạo JWT Token mới mang vai trò đã được nâng cấp
        var newGrantedToken = Batdongsancode.Helpers.JwtHelper.GenerateToken(user, config);

        var grantedLabelParts = new List<string>();
        var grantedRoleSetLower = new HashSet<string>(selectedRoles, StringComparer.OrdinalIgnoreCase);
        if (grantedRoleSetLower.Contains("Buyer")) grantedLabelParts.Add("Người mua");
        if (grantedRoleSetLower.Contains("Seller")) grantedLabelParts.Add("Người bán");
        if (grantedRoleSetLower.Contains("Tenant")) grantedLabelParts.Add("Người thuê");
        if (grantedRoleSetLower.Contains("Landlord")) grantedLabelParts.Add("Cho thuê");
        if (grantedRoleSetLower.Contains("Agent")) grantedLabelParts.Add("Môi giới");

        string friendlyRoleName = grantedLabelParts.Count > 0 
            ? string.Join(" & ", grantedLabelParts) 
            : targetRole.ToString();

        var friendlyMessage = $"Đã cập nhật vai trò thành '{friendlyRoleName}' thành công!";

        return Ok(new
        {
            success = true,
            requiresKyc = false,
            message = friendlyMessage,
            user = new { user.Id, user.Email, user.FullName, Role = user.Role.ToString(), user.IsVerified, user.KycStatus },
            roles = selectedRoles,
            roleLabel = friendlyRoleName,
            accessToken = newGrantedToken,
            token = newGrantedToken
        });
    }

    private static bool IsSafeAvatarUrl(string url)
    {
        if (url.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)
            || url.StartsWith("/images/", StringComparison.OrdinalIgnoreCase))
            return !url.Contains("..", StringComparison.Ordinal);
        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    private static async Task<bool> HasValidAvatarSignatureAsync(IFormFile file, string ext)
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
            ".jpg" or ".jpeg" => bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => bytesRead >= 4 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".gif" => bytesRead >= 6 && header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x38 && (header[4] == 0x37 || header[4] == 0x39) && header[5] == 0x61,
            ".webp" => bytesRead >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            _ => false
        };
    }
}

public class UpdateProfileRequest
{
    public string? FullName { get; set; }
    public string? NewPassword { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Phone { get; set; }
    public string? Bio { get; set; }
    public string? SocialLinks { get; set; }
    public string? Gender { get; set; }
    public string? Nationality { get; set; }
    public string? Location { get; set; }
}

