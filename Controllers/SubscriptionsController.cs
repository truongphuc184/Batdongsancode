using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Batdongsancode.Data;
using Batdongsancode.Models;
using Microsoft.EntityFrameworkCore;

namespace Batdongsancode.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SubscriptionsController : ControllerBase
{
    private readonly AppDbContext _context;

    public SubscriptionsController(AppDbContext context)
    {
        _context = context;
    }

    private static bool CanUserBuyPackages(User user)
    {
        return user.Role.HasFlag(Role.Seller)
            || user.Role.HasFlag(Role.Landlord)
            || user.Role.HasFlag(Role.Agent)
            || user.Role.HasFlag(Role.Broker);
    }

    private bool IsAdminClaim()
    {
        var roleClaim = User.FindFirst("role")?.Value
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        return roleClaim != null && roleClaim
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(r => r.Equals("Admin", StringComparison.OrdinalIgnoreCase));
    }

    private static int GetPackageRank(string? packageName)
    {
        if (string.IsNullOrWhiteSpace(packageName)) return 0;
        if (packageName.Contains("Cao cấp", StringComparison.OrdinalIgnoreCase)) return 3;
        if (packageName.Contains("Tiêu chuẩn", StringComparison.OrdinalIgnoreCase)) return 2;
        if (packageName.Contains("Cơ bản", StringComparison.OrdinalIgnoreCase)) return 1;
        return 0;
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

    // 1. Xem danh sách các gói dịch vụ hội viên
    [HttpGet("packages")]
    public IActionResult GetPackages()
    {
        var packages = new[]
        {
            new
            {
                Id = "basic",
                Name = "Hội viên Cơ bản",
                Subtitle = "Phù hợp với môi giới mới hoặc giỏ hàng nhỏ",
                Price = 467000,
                OriginalPrice = 675000,
                Discount = "31%",
                Savings = "208.000 đ/tháng",
                Pushes = 15,
                VipPosts = 0,
                Features = new[]
                {
                    "15 lượt đẩy tin (dùng đẩy lẻ, đẩy đồng loạt hoặc quy đổi nâng Tin Nổi bật / VIP)",
                    "Mở khóa Đẩy đồng loạt toàn bộ tin đang hiển thị (push-all)",
                    "Mở khóa Hẹn giờ công khai tin & Quản lý khách quan tâm (CRM 6 bước)",
                    "Xuất Hóa đơn VAT 10% khổ A4"
                },
                IsHot = false
            },
            new
            {
                Id = "standard",
                Name = "Hội viên Tiêu chuẩn",
                Subtitle = "Phù hợp với môi giới chuyên nghiệp có giỏ hàng từ 10 BĐS",
                Price = 1267000,
                OriginalPrice = 1890000,
                Discount = "33%",
                Savings = "623.000 đ/tháng",
                Pushes = 30,
                VipPosts = 0,
                Features = new[]
                {
                    "30 lượt đẩy tin (dùng đẩy lẻ, đẩy đồng loạt hoặc quy đổi nâng Tin Nổi bật / VIP)",
                    "Mở khóa Đẩy tin tự động theo giờ vàng (tối đa 2 khung giờ/ngày)",
                    "Mở khóa Đẩy đồng loạt (push-all) & Hẹn giờ công khai tin",
                    "Báo cáo hiệu suất lượt xem, CRM 6 bước & Xuất Hóa đơn VAT 10% A4"
                },
                IsHot = true
            },
            new
            {
                Id = "premium",
                Name = "Hội viên Cao cấp",
                Subtitle = "Phù hợp với môi giới có giỏ hàng và ngân sách quảng cáo lớn",
                Price = 2200000,
                OriginalPrice = 3590000,
                Discount = "39%",
                Savings = "1.390.000 đ/tháng",
                Pushes = 50,
                VipPosts = 0,
                Features = new[]
                {
                    "50 lượt đẩy tin (dùng đẩy lẻ, đẩy đồng loạt hoặc quy đổi nâng Tin Nổi bật / VIP)",
                    "Mở khóa Đẩy tin tự động đa khung giờ vàng (tối đa 4 khung giờ/ngày)",
                    "Mở khóa Báo cáo xu hướng & thị phần thị trường BĐS (Market Analytics)",
                    "Đẩy đồng loạt (push-all), Hẹn giờ công khai tin, CRM 6 bước & Hóa đơn VAT 10% A4"
                },
                IsHot = false
            }
        };

        return Ok(packages);
    }

    // 2. Lấy trạng thái gói, số dư ví và số lượt đẩy tin của user hiện tại (Projection gọn nhẹ)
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
                u.FullName,
                u.Email,
                u.Role,
                u.CurrentPackage,
                u.PackageExpiresAt,
                u.RemainingPushes,
                u.WalletBalance,
                u.PromoBalance
            })
            .FirstOrDefaultAsync();
        if (user == null) return NotFound();

        var currentPkg = user.CurrentPackage;
        var pkgExp = user.PackageExpiresAt;
        if (pkgExp.HasValue && pkgExp.Value <= DateTime.UtcNow)
        {
            currentPkg = "Thành viên thường";
            pkgExp = null;
            await _context.Users
                .Where(u => u.Id == userId.Value)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.CurrentPackage, "Thành viên thường")
                    .SetProperty(u => u.PackageExpiresAt, (DateTime?)null));
        }

        bool canBuy = user.Role.HasFlag(Role.Seller)
            || user.Role.HasFlag(Role.Landlord)
            || user.Role.HasFlag(Role.Agent)
            || user.Role.HasFlag(Role.Broker);

        return Ok(new
        {
            user.FullName,
            user.Email,
            Role = user.Role.ToString(),
            CanBuyPackages = canBuy,
            CurrentPackage = currentPkg,
            PackageExpiresAt = pkgExp,
            user.RemainingPushes,
            user.WalletBalance,
            user.PromoBalance,
            TotalBalance = user.WalletBalance + user.PromoBalance,
            VirtualAccountNumber = $"BDSVN{user.Id:D8}"
        });
    }

    // 2.0 Nạp tiền vào Tài khoản chính (nhận thưởng +5% vào Tài khoản khuyến mãi khi nạp từ 500.000đ)
    [HttpPost("topup")]
    [Authorize]
    public async Task<IActionResult> TopUpWallet([FromBody] TopUpWalletRequest request)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        if (request.Amount < 10000 || request.Amount > 100000000)
        {
            return BadRequest(new { message = "Số tiền nạp hợp lệ từ 10.000 đ đến 100.000.000 đ." });
        }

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
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể nạp tiền vào Ví." });
        }

        if (user.Role.HasFlag(Role.Admin) || !CanUserBuyPackages(user))
        {
            await dbTx.RollbackAsync();
            return StatusCode(403, new { message = "Chức năng nạp tiền chỉ dành riêng cho tài khoản có quyền đăng tin (Người bán, Cho thuê, Môi giới)." });
        }

        long bonusAmount = request.Amount >= 500000 ? (long)Math.Round(request.Amount * 0.05m, MidpointRounding.AwayFromZero) : 0;
        user.WalletBalance += request.Amount;
        user.PromoBalance += bonusAmount;

        var paymentMethod = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Chuyển khoản VietQR" : request.PaymentMethod.Trim();
        var txnCode = $"TOP-{DateTime.UtcNow:MMddHHmm}{Random.Shared.Next(10, 99)}";
        var txn = new PackageTransaction
        {
            TransactionCode = txnCode,
            UserId = user.Id,
            UserName = user.FullName,
            UserEmail = user.Email,
            UserPhone = user.Phone,
            PackageId = "wallet_topup",
            PackageName = bonusAmount > 0
                ? $"Nạp tiền vào tài khoản (+{bonusAmount:N0}đ KM)"
                : "Nạp tiền vào Tài khoản chính",
            AddedPushes = 0,
            Amount = request.Amount,
            PaymentMethod = paymentMethod,
            CreatedAt = DateTime.UtcNow,
            IsRetail = true,
            Status = "Thành công"
        };

        _context.PackageTransactions.Add(txn);
        await _context.SaveChangesAsync();
        await dbTx.CommitAsync();

        var bonusText = bonusAmount > 0 ? $" Tặng thêm {bonusAmount:N0} đ vào Tài khoản khuyến mãi!" : "";
        return Ok(new
        {
            success = true,
            message = $"Nạp thành công {request.Amount:N0} đ qua {paymentMethod}!{bonusText}",
            amount = request.Amount,
            bonusAmount,
            walletBalance = user.WalletBalance,
            promoBalance = user.PromoBalance,
            totalBalance = user.WalletBalance + user.PromoBalance,
            transactionCode = txn.TransactionCode,
            transaction = txn
        });
    }

    // 2.1 Lấy lịch sử giao dịch (mua gói & nạp tiền) của người dùng hiện tại
    [HttpGet("my-history")]
    [Authorize]
    public async Task<IActionResult> GetMyHistory()
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId.Value)
            .Select(u => new { u.Id, u.Email, u.Role })
            .FirstOrDefaultAsync();
        if (user == null) return NotFound();

        bool canBuy = user.Role.HasFlag(Role.Seller)
            || user.Role.HasFlag(Role.Landlord)
            || user.Role.HasFlag(Role.Agent)
            || user.Role.HasFlag(Role.Broker);
        if (!canBuy)
        {
            return StatusCode(403, new
            {
                message = "Lịch sử nạp tiền & mua gói chỉ dành cho tài khoản có vai trò đăng tin (Người bán, Cho thuê, Môi giới)."
            });
        }

        var emailLower = (user.Email ?? "").ToLower();
        var transactions = await _context.PackageTransactions
            .Where(t => t.UserId == user.Id || (!string.IsNullOrEmpty(emailLower) && t.UserEmail.ToLower() == emailLower))
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        var totalSpent = transactions
            .Where(t => t.PackageId != "wallet_topup" && t.PackageId != "wallet_withdraw" && t.Status == "Thành công")
            .Sum(t => t.Amount);
        var totalTopup = transactions
            .Where(t => t.PackageId == "wallet_topup" && t.Status == "Thành công")
            .Sum(t => t.Amount);
        var totalWithdrawn = transactions
            .Where(t => t.PackageId == "wallet_withdraw" && t.Status == "Thành công")
            .Sum(t => t.Amount);
        var totalPushesBought = transactions.Sum(t => t.AddedPushes);

        return Ok(new
        {
            totalTransactions = transactions.Count,
            totalSpent,
            totalTopup,
            totalWithdrawn,
            totalPushesBought,
            transactions
        });
    }

    // 2.0b Gửi yêu cầu rút tiền từ Tài khoản chính (trừ tạm thời ngay, trạng thái "Chờ duyệt" chờ Admin duyệt/từ chối)
    [HttpPost("withdraw")]
    [Authorize]
    public async Task<IActionResult> RequestWithdraw([FromBody] WithdrawWalletRequest request)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var bankName = (request.BankName ?? "").Trim();
        var accountNumber = (request.BankAccountNumber ?? "").Trim();
        var accountHolder = (request.AccountHolderName ?? "").Trim().ToUpperInvariant();

        if (request.Amount < 50000)
        {
            return BadRequest(new { message = "Số tiền rút tối thiểu là 50.000 đ." });
        }

        if (string.IsNullOrWhiteSpace(bankName) || string.IsNullOrWhiteSpace(accountNumber) || string.IsNullOrWhiteSpace(accountHolder))
        {
            return BadRequest(new { message = "Vui lòng nhập đầy đủ Ngân hàng nhận, Số tài khoản và Tên chủ tài khoản." });
        }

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
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể gửi yêu cầu rút tiền." });
        }

        if (user.Role.HasFlag(Role.Admin) || !CanUserBuyPackages(user))
        {
            await dbTx.RollbackAsync();
            return StatusCode(403, new { message = "Chức năng rút tiền chỉ dành cho tài khoản có Ví BĐS (Người bán, Cho thuê, Môi giới)." });
        }

        if (request.Amount > user.WalletBalance)
        {
            await dbTx.RollbackAsync();
            return BadRequest(new { message = $"Số dư Tài khoản chính ({user.WalletBalance:N0} đ) không đủ để rút {request.Amount:N0} đ. (Không thể rút từ Tài khoản khuyến mãi)" });
        }

        // Trừ tạm thời khỏi Tài khoản chính trong transaction có khóa hàng (UPDLOCK, ROWLOCK)
        user.WalletBalance -= request.Amount;

        var txnCode = $"WDR-{DateTime.UtcNow:MMddHHmm}{Random.Shared.Next(10, 99)}";
        var rawDesc = $"Rút tiền về {bankName} - STK {accountNumber} ({accountHolder})";
        var rawMethod = $"{bankName} • {accountNumber}";

        var txn = new PackageTransaction
        {
            TransactionCode = txnCode,
            UserId = user.Id,
            UserName = user.FullName,
            UserEmail = user.Email,
            UserPhone = user.Phone,
            PackageId = "wallet_withdraw",
            PackageName = rawDesc.Length > 200 ? rawDesc[..200] : rawDesc,
            AddedPushes = 0,
            Amount = request.Amount,
            PaymentMethod = rawMethod.Length > 100 ? rawMethod[..100] : rawMethod,
            CreatedAt = DateTime.UtcNow,
            IsRetail = true,
            Status = "Chờ duyệt"
        };

        _context.PackageTransactions.Add(txn);
        await _context.SaveChangesAsync();
        await dbTx.CommitAsync();

        return Ok(new
        {
            success = true,
            message = $"Đã gửi yêu cầu rút {request.Amount:N0} đ về {bankName} ({accountNumber}). Số tiền đã được tạm giữ và đang chờ Admin phê duyệt.",
            amount = request.Amount,
            walletBalance = user.WalletBalance,
            promoBalance = user.PromoBalance,
            totalBalance = user.WalletBalance + user.PromoBalance,
            transactionCode = txn.TransactionCode,
            transaction = txn
        });
    }

    // 2.0c [ADMIN] Danh sách yêu cầu rút tiền
    [HttpGet("withdrawals")]
    [Authorize]
    public async Task<IActionResult> GetWithdrawals()
    {
        if (!IsAdminClaim())
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền quản lý yêu cầu rút tiền." });

        var list = await _context.PackageTransactions
            .Where(t => t.PackageId == "wallet_withdraw")
            .OrderByDescending(t => t.Status == "Chờ duyệt")
            .ThenByDescending(t => t.CreatedAt)
            .ToListAsync();

        return Ok(new
        {
            pendingCount = list.Count(t => t.Status == "Chờ duyệt"),
            approvedCount = list.Count(t => t.Status == "Thành công"),
            rejectedCount = list.Count(t => t.Status == "Từ chối"),
            totalPendingAmount = list.Where(t => t.Status == "Chờ duyệt").Sum(t => t.Amount),
            totalApprovedAmount = list.Where(t => t.Status == "Thành công").Sum(t => t.Amount),
            withdrawals = list
        });
    }

    // 2.0d [ADMIN] Phê duyệt yêu cầu rút tiền -> Thành công (có khóa hàng chống xử lý đúp)
    [HttpPut("withdrawals/{id}/approve")]
    [Authorize]
    public async Task<IActionResult> ApproveWithdrawal(int id)
    {
        if (!IsAdminClaim())
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền duyệt rút tiền." });

        await using var dbTx = await _context.Database.BeginTransactionAsync();
        var txn = await _context.PackageTransactions
            .FromSqlInterpolated($"SELECT * FROM PackageTransactions WITH (UPDLOCK, ROWLOCK) WHERE Id = {id} AND PackageId = 'wallet_withdraw'")
            .FirstOrDefaultAsync();
        if (txn == null)
        {
            await dbTx.RollbackAsync();
            return NotFound(new { message = "Không tìm thấy yêu cầu rút tiền này." });
        }

        if (!string.Equals(txn.Status, "Chờ duyệt", StringComparison.OrdinalIgnoreCase))
        {
            await dbTx.RollbackAsync();
            return BadRequest(new { message = $"Yêu cầu này đã được xử lý trước đó (Trạng thái: {txn.Status})." });
        }

        txn.Status = "Thành công";
        await _context.SaveChangesAsync();
        await dbTx.CommitAsync();

        return Ok(new
        {
            success = true,
            message = $"Đã phê duyệt yêu cầu rút tiền {txn.TransactionCode} ({txn.Amount:N0} đ) của {txn.UserName}.",
            transaction = txn
        });
    }

    // 2.0e [ADMIN] Từ chối yêu cầu rút tiền -> Hoàn lại tiền vào Tài khoản chính của user (có khóa hàng chống hoàn tiền 2 lần)
    [HttpPut("withdrawals/{id}/reject")]
    [Authorize]
    public async Task<IActionResult> RejectWithdrawal(int id, [FromBody] RejectWithdrawalRequest? request)
    {
        if (!IsAdminClaim())
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền từ chối rút tiền." });

        await using var dbTx = await _context.Database.BeginTransactionAsync();
        var txn = await _context.PackageTransactions
            .FromSqlInterpolated($"SELECT * FROM PackageTransactions WITH (UPDLOCK, ROWLOCK) WHERE Id = {id} AND PackageId = 'wallet_withdraw'")
            .FirstOrDefaultAsync();
        if (txn == null)
        {
            await dbTx.RollbackAsync();
            return NotFound(new { message = "Không tìm thấy yêu cầu rút tiền này." });
        }

        if (!string.Equals(txn.Status, "Chờ duyệt", StringComparison.OrdinalIgnoreCase))
        {
            await dbTx.RollbackAsync();
            return BadRequest(new { message = $"Yêu cầu này đã được xử lý trước đó (Trạng thái: {txn.Status})." });
        }

        User? targetUser = null;
        if (txn.UserId.HasValue)
        {
            targetUser = await LoadUserForUpdateAsync(txn.UserId.Value);
        }
        if (targetUser == null && !string.IsNullOrWhiteSpace(txn.UserEmail))
        {
            var emailLower = txn.UserEmail.ToLower();
            var matchedId = await _context.Users.AsNoTracking()
                .Where(u => u.Email.ToLower() == emailLower)
                .Select(u => (int?)u.Id)
                .FirstOrDefaultAsync();
            if (matchedId.HasValue)
                targetUser = await LoadUserForUpdateAsync(matchedId.Value);
        }

        if (targetUser != null)
        {
            targetUser.WalletBalance += txn.Amount;
        }

        txn.Status = "Từ chối";
        var reason = (request?.Reason ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(reason))
        {
            var updatedDesc = $"{txn.PackageName} [Từ chối: {reason}]";
            txn.PackageName = updatedDesc.Length > 200 ? updatedDesc[..200] : updatedDesc;
        }

        await _context.SaveChangesAsync();
        await dbTx.CommitAsync();

        return Ok(new
        {
            success = true,
            message = $"Đã từ chối lệnh {txn.TransactionCode} và hoàn trả {txn.Amount:N0} đ vào Tài khoản chính của {txn.UserName}.",
            refundedAmount = txn.Amount,
            userWalletBalance = targetUser?.WalletBalance,
            transaction = txn
        });
    }

    // 2.2 Lấy chi tiết Hóa đơn theo mã giao dịch (PAY-xxx) hoặc Id
    [HttpGet("invoice/{codeOrId}")]
    [Authorize]
    public async Task<IActionResult> GetInvoice(string codeOrId)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var caller = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId.Value)
            .Select(u => new { u.Id, u.Email, u.Role })
            .FirstOrDefaultAsync();
        if (caller == null) return NotFound();

        bool isAdmin = caller.Role.HasFlag(Role.Admin);

        PackageTransaction? txn = null;
        if (int.TryParse(codeOrId, out var numericId))
        {
            txn = await _context.PackageTransactions.FirstOrDefaultAsync(t => t.Id == numericId);
        }

        if (txn == null)
        {
            var codeUpper = (codeOrId ?? "").Trim().ToUpper();
            txn = await _context.PackageTransactions.FirstOrDefaultAsync(t => t.TransactionCode.ToUpper() == codeUpper);
        }

        if (txn == null)
        {
            return NotFound(new { message = "Không tìm thấy hóa đơn / mã giao dịch này trong hệ thống." });
        }

        bool isOwner = txn.UserId == caller.Id
            || (!string.IsNullOrWhiteSpace(caller.Email) && string.Equals(txn.UserEmail, caller.Email, StringComparison.OrdinalIgnoreCase));

        if (!isAdmin && !isOwner)
        {
            return StatusCode(403, new { message = "Bạn không có quyền xem hoặc xuất hóa đơn của người dùng khác." });
        }
        bool callerCanBuy = caller.Role.HasFlag(Role.Seller)
            || caller.Role.HasFlag(Role.Landlord)
            || caller.Role.HasFlag(Role.Agent)
            || caller.Role.HasFlag(Role.Broker);
        if (!isAdmin && txn.PackageId != "wallet_topup" && !callerCanBuy)
        {
            return StatusCode(403, new
            {
                message = "Chỉ tài khoản có vai trò mua gói dịch vụ (Người bán, Cho thuê, Môi giới) hoặc Quản trị viên mới có quyền xem/xuất hóa đơn gói."
            });
        }

        // Bổ sung thông tin khách hàng từ bảng Users (Projection gọn nhẹ, không tải ảnh KYC)
        var buyerUser = txn.UserId.HasValue
            ? await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == txn.UserId.Value)
                .Select(u => new { u.FullName, u.Email, u.Phone, u.TaxCode, u.TaxType, u.Role })
                .FirstOrDefaultAsync()
            : null;
        if (buyerUser == null && !string.IsNullOrWhiteSpace(txn.UserEmail))
        {
            var emailLower = txn.UserEmail.ToLower();
            buyerUser = await _context.Users
                .AsNoTracking()
                .Where(u => u.Email.ToLower() == emailLower)
                .Select(u => new { u.FullName, u.Email, u.Phone, u.TaxCode, u.TaxType, u.Role })
                .FirstOrDefaultAsync();
        }

        int addedPushes = txn.AddedPushes > 0 ? txn.AddedPushes : ResolvePackagePushes(txn.PackageId);
        long totalAmount = txn.Amount;
        long subTotal = (long)Math.Round(totalAmount / 1.1m, MidpointRounding.AwayFromZero);
        long vatAmount = totalAmount - subTotal;

        var invoiceNumber = $"INV-{txn.CreatedAt:yyyyMMdd}-{txn.Id:D4}";

        string durationLabel = (txn.PackageId ?? "").ToLower() switch
        {
            "wallet_topup" => "Nạp tiền vào Ví BĐS (Hiệu lực tức thì)",
            "wallet_withdraw" => "Yêu cầu rút tiền về tài khoản ngân hàng",
            "push_retail_direct" or "push_bulk_wallet" or "push_auto_wallet" => "Đẩy tin ưu tiên tức thì (1 lần)",
            "upgrade_vip" => txn.PackageName.Contains("30 ngày", StringComparison.OrdinalIgnoreCase)
                ? "30 ngày kể từ thời điểm nâng cấp"
                : (txn.PackageName.Contains("15 ngày", StringComparison.OrdinalIgnoreCase)
                    ? "15 ngày kể từ thời điểm nâng cấp"
                    : "7 ngày kể từ thời điểm nâng cấp"),
            _ => txn.IsRetail
                ? "Vĩnh viễn (Không giới hạn thời gian)"
                : (txn.PackageName.Contains("(6 tháng)", StringComparison.OrdinalIgnoreCase)
                    ? "180 ngày (6 tháng) kể từ ngày kích hoạt"
                    : (txn.PackageName.Contains("(3 tháng)", StringComparison.OrdinalIgnoreCase)
                        ? "90 ngày (3 tháng) kể từ ngày kích hoạt"
                        : "30 ngày (1 tháng) kể từ ngày kích hoạt"))
        };

        return Ok(new
        {
            id = txn.Id,
            invoiceNumber,
            transactionCode = txn.TransactionCode,
            packageId = txn.PackageId,
            packageName = txn.PackageName,
            addedPushes,
            isRetail = txn.IsRetail,
            durationLabel,
            amount = totalAmount,
            subTotal,
            vatRate = 10,
            vatAmount,
            paymentMethod = txn.PaymentMethod,
            status = txn.Status,
            createdAt = txn.CreatedAt,
            customer = new
            {
                name = !string.IsNullOrWhiteSpace(txn.UserName) ? txn.UserName : (buyerUser?.FullName ?? "Khách hàng"),
                email = !string.IsNullOrWhiteSpace(txn.UserEmail) ? txn.UserEmail : (buyerUser?.Email ?? ""),
                phone = !string.IsNullOrWhiteSpace(txn.UserPhone) ? txn.UserPhone : (buyerUser?.Phone ?? "Chưa cập nhật"),
                taxCode = buyerUser?.TaxCode ?? "",
                taxType = buyerUser?.TaxType ?? "Cá nhân",
                role = buyerUser?.Role.ToString() ?? "Seller"
            },
            provider = new
            {
                companyName = "CÔNG TY CỔ PHẦN CÔNG NGHỆ BẤT ĐỘNG SẢN VIỆT NAM (BATDONGSAN.VN)",
                taxCode = "0109876543",
                address = "Tầng 12, Tòa nhà Capital Place, 29 Liễu Giai, Ba Đình, Hà Nội",
                hotline = "1900 6868",
                email = "billing@batdongsan.vn",
                website = "https://batdongsan.vn"
            }
        });
    }

    // 3. Mua gói dịch vụ & Thanh toán
    [HttpPost("buy")]
    [Authorize]
    public async Task<IActionResult> BuyPackage([FromBody] BuyPackageRequest request)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        int addedPushes = 0;
        string packageName = "";
        long packagePrice = 0;
        bool isRetail = false;
        var pkgIdLower = (request.PackageId ?? "").Trim().ToLower();

        switch (pkgIdLower)
        {
            // Các gói lẻ & gói combo chính chủ (1-2 lần/năm, không giới hạn thời gian)
            case "push_single":
                addedPushes = 1;
                packagePrice = 15000;
                packageName = "Đẩy tin lẻ 1 lượt";
                isRetail = true;
                break;
            case "push_quick_3":
                addedPushes = 3;
                packagePrice = 39000;
                packageName = "Combo Bán nhanh 3 lượt";
                isRetail = true;
                break;
            case "push_weekend":
                addedPushes = 4;
                packagePrice = 49000;
                packageName = "Gói Cuối tuần vàng (4 lượt)";
                isRetail = true;
                break;
            case "push_owner_10":
                addedPushes = 10;
                packagePrice = 99000;
                packageName = "Gói Chính chủ 10 lượt (Vĩnh viễn)";
                isRetail = true;
                break;

            // Các gói hội viên theo tháng (Dành cho môi giới có nhiều căn)
            case "basic":
                addedPushes = 15;
                packagePrice = 467000;
                packageName = "Hội viên Cơ bản";
                break;
            case "standard":
                addedPushes = 30;
                packagePrice = 1267000;
                packageName = "Hội viên Tiêu chuẩn";
                break;
            case "premium":
                addedPushes = 50;
                packagePrice = 2200000;
                packageName = "Hội viên Cao cấp";
                break;
            default:
                return BadRequest(new { message = "Gói dịch vụ không hợp lệ" });
        }

        int durationMonths = isRetail ? 0 : (request.DurationMonths == 6 ? 6 : (request.DurationMonths == 3 ? 3 : 1));
        if (!isRetail && durationMonths > 1)
        {
            decimal multiplier = durationMonths == 6 ? 6m * 0.82m : 3m * 0.90m;
            packagePrice = (long)Math.Round(packagePrice * multiplier, MidpointRounding.AwayFromZero);
            addedPushes *= durationMonths;
        }
        string displayPackageName = (!isRetail && durationMonths > 1)
            ? $"{packageName} ({durationMonths} tháng)"
            : packageName;

        var nowUtc = DateTime.UtcNow;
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
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị tạm khóa nên không thể mua gói dịch vụ." });
        }

        // Chỉ tài khoản có quyền đăng tin mới được mua gói dịch vụ
        if (!CanUserBuyPackages(user))
        {
            await dbTx.RollbackAsync();
            return StatusCode(403, new
            {
                message = "Gói dịch vụ hội viên chỉ dành riêng cho tài khoản có quyền đăng tin (Người bán, Cho thuê, Môi giới). Tài khoản Người mua, Người thuê hoặc Quản trị viên không thể mua các gói dịch vụ này."
            });
        }

        NormalizeExpiredPackage(user, nowUtc);

        // Hỗ trợ thanh toán trực tiếp bằng Số dư Tài khoản (ưu tiên trừ TK Khuyến mãi trước, TK Chính sau)
        var paymentMethod = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "VNPAY QR" : request.PaymentMethod.Trim();
        bool payByWallet = paymentMethod.Equals("WALLET", StringComparison.OrdinalIgnoreCase)
            || paymentMethod.Contains("Số dư", StringComparison.OrdinalIgnoreCase)
            || paymentMethod.Contains("Ví BĐS", StringComparison.OrdinalIgnoreCase);

        if (payByWallet)
        {
            // LUỒNG THANH TOÁN BẰNG VÍ BĐS (REAL-TIME, có khóa hàng UPDLOCK/ROWLOCK):
            // Kiểm tra tổng số dư và trừ tiền trực tiếp ngay trong cùng transaction DB
            // (ưu tiên trừ Tài khoản khuyến mãi trước, Tài khoản chính sau).
            long totalBalance = user.WalletBalance + user.PromoBalance;
            if (totalBalance < packagePrice)
            {
                await dbTx.RollbackAsync();
                long missing = packagePrice - totalBalance;
                return BadRequest(new
                {
                    code = "INSUFFICIENT_BALANCE",
                    missingAmount = missing,
                    message = $"Số dư ví không đủ (thiếu {missing:N0} đ). Vui lòng nạp thêm tiền vào Ví BĐS!"
                });
            }

            long usedPromo = Math.Min(user.PromoBalance, packagePrice);
            long usedMain = packagePrice - usedPromo;
            user.PromoBalance -= usedPromo;
            user.WalletBalance -= usedMain;
            paymentMethod = usedPromo > 0
                ? $"Ví BĐS (TK Chính {usedMain:N0}đ + KM {usedPromo:N0}đ)"
                : "Số dư Ví BĐS";
        }
        else
        {
            // LUỒNG THANH TOÁN CHUYỂN KHOẢN / CỔNG NGOÀI (VNPAY QR, MoMo, Chuyển khoản ngân hàng):
            // [CƠ CHẾ GIẢ LẬP PHỤC VỤ MÔI TRƯỜNG ĐỒ ÁN / DEMO]
            // Trong bản đồ án/demo không kết nối merchant thật, hệ thống giả lập xác nhận giao dịch thành công
            // ngay sau khi người dùng hoàn tất bước quét mã QR và bấm "Tôi đã thanh toán", đồng thời cộng lượt đẩy tức thì.
            // Khi triển khai thực tế (Production): cần lưu PackageTransaction ở trạng thái "Chờ thanh toán" (Pending),
            // KHÔNG cộng RemainingPushes / CurrentPackage ngay tại endpoint này, mà chỉ kích hoạt gói khi nhận
            // Webhook / IPN callback hợp lệ đã xác thực chữ ký HMAC-SHA512 từ cổng VNPAY / ngân hàng.
        }

        // Cập nhật gói Hội viên & thời hạn (chỉ áp dụng cho gói tháng, KHÔNG ghi đè hạ gói cao đang còn hạn hoặc ghi đè bằng gói lẻ)
        if (!isRetail)
        {
            int curRank = GetPackageRank(user.CurrentPackage);
            int newRank = GetPackageRank(packageName);
            if (newRank >= curRank)
            {
                user.CurrentPackage = packageName;
                var baseExpiry = (user.PackageExpiresAt.HasValue && user.PackageExpiresAt.Value > nowUtc && newRank == curRank)
                    ? user.PackageExpiresAt.Value
                    : nowUtc;
                user.PackageExpiresAt = baseExpiry.AddDays(durationMonths * 30);
            }
        }
        user.RemainingPushes += addedPushes;

        // Ghi nhận giao dịch vào Database (bảng PackageTransactions)
        var txnCode = $"PAY-{nowUtc:MMddHHmm}{Random.Shared.Next(10, 99)}";
        var txn = new PackageTransaction
        {
            TransactionCode = txnCode,
            UserId = user.Id,
            UserName = user.FullName,
            UserEmail = user.Email,
            UserPhone = user.Phone,
            PackageId = pkgIdLower,
            PackageName = displayPackageName,
            AddedPushes = addedPushes,
            Amount = packagePrice,
            PaymentMethod = paymentMethod,
            CreatedAt = nowUtc,
            IsRetail = isRetail,
            Status = "Thành công"
        };

        _context.PackageTransactions.Add(txn);
        await _context.SaveChangesAsync();
        await dbTx.CommitAsync();

        var expiresAt = isRetail ? (DateTime?)null : user.PackageExpiresAt;
        var successMsg = isRetail
            ? $"Đăng ký gói thành công qua {paymentMethod}! Đã cộng thêm {addedPushes} lượt đẩy tin ({displayPackageName})."
            : $"Đăng ký gói thành công! Tài khoản đã được nâng cấp lên '{displayPackageName}' và cộng thêm {addedPushes} lượt đẩy tin.";

        return Ok(new
        {
            success = true,
            message = successMsg,
            currentPackage = user.CurrentPackage,
            packageExpiresAt = user.PackageExpiresAt,
            remainingPushes = user.RemainingPushes,
            walletBalance = user.WalletBalance,
            promoBalance = user.PromoBalance,
            totalBalance = user.WalletBalance + user.PromoBalance,
            durationMonths,
            expiresAt,
            transactionCode = txn.TransactionCode,
            invoiceId = txn.Id,
            transaction = txn
        });
    }

    // 4. [ADMIN] Thống kê doanh thu và lịch sử thanh toán gói dịch vụ hội viên & gói đẩy tin lẻ
    [HttpGet("admin-revenue")]
    [Authorize]
    public async Task<IActionResult> GetAdminRevenue()
    {
        if (!IsAdminClaim())
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền xem doanh thu hệ thống" });

        long basicRevenue = 0, standardRevenue = 0, premiumRevenue = 0;
        int basicCount = 0, standardCount = 0, premiumCount = 0;

        long pushSingleRevenue = 0, pushQuick3Revenue = 0, pushWeekendRevenue = 0, pushOwner10Revenue = 0, directWalletPushRevenue = 0, upgradeVipRevenue = 0;
        int pushSingleCount = 0, pushQuick3Count = 0, pushWeekendCount = 0, pushOwner10Count = 0, directWalletPushCount = 0, upgradeVipCount = 0;

        var txnsCopy = await _context.PackageTransactions
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        long topupRevenue = 0;
        int topupCount = 0;
        int pendingWithdrawalsCount = 0;

        foreach (var t in txnsCopy)
        {
            if (string.Equals(t.PackageId, "wallet_topup", StringComparison.OrdinalIgnoreCase))
            {
                topupRevenue += t.Amount;
                topupCount++;
                continue;
            }
            if (string.Equals(t.PackageId, "wallet_withdraw", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(t.Status, "Chờ duyệt", StringComparison.OrdinalIgnoreCase))
                {
                    pendingWithdrawalsCount++;
                }
                continue;
            }
            switch (t.PackageId.ToLower())
            {
                case "basic":
                    basicRevenue += t.Amount;
                    basicCount++;
                    break;
                case "standard":
                    standardRevenue += t.Amount;
                    standardCount++;
                    break;
                case "premium":
                    premiumRevenue += t.Amount;
                    premiumCount++;
                    break;
                case "push_single":
                    pushSingleRevenue += t.Amount;
                    pushSingleCount++;
                    break;
                case "push_quick_3":
                    pushQuick3Revenue += t.Amount;
                    pushQuick3Count++;
                    break;
                case "push_weekend":
                    pushWeekendRevenue += t.Amount;
                    pushWeekendCount++;
                    break;
                case "push_owner_10":
                    pushOwner10Revenue += t.Amount;
                    pushOwner10Count++;
                    break;
                case "push_retail_direct":
                case "push_bulk_wallet":
                case "push_auto_wallet":
                    directWalletPushRevenue += t.Amount;
                    directWalletPushCount++;
                    break;
                case "upgrade_vip":
                    upgradeVipRevenue += t.Amount;
                    upgradeVipCount++;
                    break;
            }
        }

        long monthlyRevenue = basicRevenue + standardRevenue + premiumRevenue;
        int monthlyCount = basicCount + standardCount + premiumCount;

        long retailRevenue = pushSingleRevenue + pushQuick3Revenue + pushWeekendRevenue + pushOwner10Revenue + directWalletPushRevenue + upgradeVipRevenue;
        int retailCount = pushSingleCount + pushQuick3Count + pushWeekendCount + pushOwner10Count + directWalletPushCount + upgradeVipCount;

        long totalRevenue = monthlyRevenue + retailRevenue;

        return Ok(new
        {
            totalRevenue,
            totalTransactions = txnsCopy.Count,
            topupRevenue,
            topupCount,
            pendingWithdrawalsCount,
            monthlyRevenue,
            monthlyCount,
            retailRevenue,
            retailCount,
            packages = new
            {
                basic = new { name = "Hội viên Cơ bản", count = basicCount, revenue = basicRevenue, price = 467000 },
                standard = new { name = "Hội viên Tiêu chuẩn", count = standardCount, revenue = standardRevenue, price = 1267000 },
                premium = new { name = "Hội viên Cao cấp", count = premiumCount, revenue = premiumRevenue, price = 2200000 },
                pushSingle = new { name = "Đẩy lẻ 1 lượt", count = pushSingleCount, revenue = pushSingleRevenue, price = 15000 },
                pushQuick3 = new { name = "Bán nhanh 3 lượt", count = pushQuick3Count, revenue = pushQuick3Revenue, price = 39000 },
                pushWeekend = new { name = "Cuối tuần vàng", count = pushWeekendCount, revenue = pushWeekendRevenue, price = 49000 },
                pushOwner10 = new { name = "Chính chủ vĩnh viễn", count = pushOwner10Count, revenue = pushOwner10Revenue, price = 99000 },
                directWalletPush = new { name = "Đẩy tin trừ Ví trực tiếp (Lẻ/Hàng loạt/Tự động)", count = directWalletPushCount, revenue = directWalletPushRevenue, price = 15000 },
                upgradeVip = new { name = "Nâng cấp Tin Nổi bật / VIP (7/15/30 ngày)", count = upgradeVipCount, revenue = upgradeVipRevenue, price = 150000 },
            },
            transactions = txnsCopy
        });
    }

    private static int ResolvePackagePushes(string packageId)
    {
        return (packageId ?? "").ToLower() switch
        {
            "push_single" => 1,
            "push_quick_3" => 3,
            "push_weekend" => 4,
            "push_owner_10" => 10,
            "basic" => 15,
            "standard" => 30,
            "premium" => 50,
            _ => 0
        };
    }

    private int? GetCurrentUserId()
    {
        var subClaim = User.FindFirst("sub")?.Value
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(subClaim, out var id) ? id : null;
    }
}

public class BuyPackageRequest
{
    public string PackageId { get; set; } = "standard";
    public string PaymentMethod { get; set; } = "VNPay QR";
    public int DurationMonths { get; set; } = 1;
}

public class TopUpWalletRequest
{
    public long Amount { get; set; }
    public string PaymentMethod { get; set; } = "Chuyển khoản VietQR";
}

public class WithdrawWalletRequest
{
    public long Amount { get; set; }
    public string BankName { get; set; } = string.Empty;
    public string BankAccountNumber { get; set; } = string.Empty;
    public string AccountHolderName { get; set; } = string.Empty;
}

public class RejectWithdrawalRequest
{
    public string? Reason { get; set; }
}
