using Batdongsancode.Data;
using Batdongsancode.DTOs.Auth;
using Batdongsancode.Helpers;
using Batdongsancode.Models;
using Batdongsancode.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Batdongsancode.Services.Implementations;

public class UserService : IUserService
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;

    public UserService(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    public async Task<(bool Success, string Message)> RegisterAsync(RegisterRequest request)
    {
        var normalizedEmail = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var fullName = (request.FullName ?? string.Empty).Trim();
        var password = (request.Password ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 100)
            return (false, "Vui lòng nhập họ và tên hợp lệ (tối đa 100 ký tự).");
        if (string.IsNullOrWhiteSpace(normalizedEmail) || !normalizedEmail.Contains('@') || normalizedEmail.Length > 100)
            return (false, "Địa chỉ email không hợp lệ (tối đa 100 ký tự).");
        if (password.Length < 6)
            return (false, "Mật khẩu phải có tối thiểu 6 ký tự.");

        // Check if email already exists (case-insensitive)
        var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
        if (existingUser != null)
            return (false, "Email đã được sử dụng.");

        // Xác định vai trò: Hỗ trợ chọn cùng lúc nhiều vai trò (ví dụ vừa Mua vừa Bán), chặn tự đăng ký quyền Admin
        Role role = Role.None;
        if (request.Roles != null && request.Roles.Count > 0)
        {
            foreach (var raw in request.Roles)
            {
                var r = raw?.Trim();
                if (string.IsNullOrEmpty(r) || int.TryParse(r, out _)) continue;
                if (Enum.TryParse<Role>(r, true, out var parsedRole))
                {
                    if (parsedRole.HasFlag(Role.Admin) || parsedRole.HasFlag(Role.Agency) || parsedRole == Role.None)
                        return (false, "Không được phép tự đăng ký tài khoản Quản trị viên hoặc vai trò hệ thống.");
                    role |= parsedRole;
                }
            }
        }
        
        if (role == Role.None)
        {
            var singleRole = request.Role?.Trim();
            if (string.IsNullOrEmpty(singleRole) || int.TryParse(singleRole, out _) || !Enum.TryParse<Role>(singleRole, true, out role) || role == Role.None)
                return (false, "Vai trò không hợp lệ.");
            if (role.HasFlag(Role.Admin) || role.HasFlag(Role.Agency))
                return (false, "Không được phép tự đăng ký tài khoản Quản trị viên.");
        }

        bool hasPostingRole = role.HasFlag(Role.Seller) || role.HasFlag(Role.Landlord) || role.HasFlag(Role.Agent) || role.HasFlag(Role.Broker);
        bool canPost = hasPostingRole || role.HasFlag(Role.Admin);

        var user = new User
        {
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            FullName = fullName,
            Role = role,
            IsActive = true,
            RemainingPushes = canPost ? 5 : 0,
            HasReceivedStarterPushes = canPost,
            CurrentPackage = "Thành viên thường",
            // Phân quyền & Rào chắn KYC: Các tài khoản mới có vai trò Người bán / Cho thuê / Môi giới khởi tạo kyc_status = 'Unverified'
            IsVerified = false,
            KycStatus = hasPostingRole ? "Unverified" : "None",
            PendingRoles = hasPostingRole ? role.ToString() : null,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return (true, "Đăng ký thành công.");
    }

    public async Task<(bool Success, string Message, AuthResponse? Response)> AuthenticateAsync(LoginRequest request)
    {
        var normalizedEmail = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalizedEmail) || string.IsNullOrEmpty(request.Password))
            return (false, "Email hoặc mật khẩu không đúng.", null);

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
        if (user == null)
            return (false, "Email hoặc mật khẩu không đúng.", null);

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return (false, "Email hoặc mật khẩu không đúng.", null);

        if (!user.IsActive)
            return (false, "Tài khoản đã bị vô hiệu hóa.", null);

        var token = JwtHelper.GenerateToken(user, _configuration);

        var response = new AuthResponse
        {
            AccessToken = token,
            TokenType = "Bearer",
            ExpiresIn = int.Parse(_configuration.GetSection("JwtSettings")["ExpirationMinutes"] ?? "60") * 60
        };

        return (true, "Đăng nhập thành công.", response);
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        return await _context.Users.FindAsync(id);
    }
}

