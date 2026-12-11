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
                    "15 voucher Đăng tin thường (Giảm 35.000 đ/lần)",
                    "15 lượt Đẩy tin thường lên đầu trang",
                    "Hỗ trợ đăng tin nhanh chóng",
                    "Thống kê lượt xem tin đăng"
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
                VipPosts = 1,
                Features = new[]
                {
                    "30 voucher Đăng tin thường",
                    "30 lượt Đẩy tin thường lên đầu trang",
                    "1 voucher Đăng tin VIP nổi bật (Giảm 400.000 đ)",
                    "Bản quyền ảnh & Đóng dấu watermark",
                    "Hẹn giờ đăng tin tự động",
                    "Báo cáo hiệu suất & Thị trường BĐS"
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
                VipPosts = 3,
                Features = new[]
                {
                    "50 voucher Đăng tin thường",
                    "50 lượt Đẩy tin thường ưu tiên cao nhất",
                    "3 voucher Đăng tin VIP đặc biệt",
                    "Huy hiệu Môi giới Chuyên nghiệp / Uy tín",
                    "Bản quyền ảnh & Hẹn giờ đăng tin",
                    "Báo cáo hiệu suất chuyên sâu"
                },
                IsHot = false
            }
        };

        return Ok(packages);
    }

    // 2. Lấy trạng thái gói, số dư ví và số lượt đẩy tin của user hiện tại
    [HttpGet("my-status")]
    [Authorize]
    public async Task<IActionResult> GetMyStatus()
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue) return Unauthorized();

        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null) return NotFound();

        return Ok(new
        {
            user.FullName,
            user.Email,
            Role = user.Role.ToString(),
            CanBuyPackages = CanUserBuyPackages(user),
            user.CurrentPackage,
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

        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null) return NotFound();

        if (user.Role.HasFlag(Role.Admin) || !CanUserBuyPackages(user))
        {
            return StatusCode(403, new { message = "Chức năng nạp tiền chỉ dành riêng cho tài khoản có quyền đăng tin (Người bán, Cho thuê, Môi giới)." });
        }

        if (request.Amount < 10000 || request.Amount > 100000000)
        {
            return BadRequest(new { message = "Số tiền nạp hợp lệ từ 10.000 đ đến 100.000.000 đ." });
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

        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null) return NotFound();

        if (!CanUserBuyPackages(user))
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
            .Where(t => t.PackageId != "wallet_topup" && t.PackageId != "wallet_withdraw")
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

        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null) return NotFound();

        if (user.Role.HasFlag(Role.Admin) || !CanUserBuyPackages(user))
        {
            return StatusCode(403, new { message = "Chức năng rút tiền chỉ dành cho tài khoản có Ví BĐS (Người bán, Cho thuê, Môi giới)." });
        }

        if (request.Amount < 50000)
        {
            return BadRequest(new { message = "Số tiền rút tối thiểu là 50.000 đ." });
        }

        if (request.Amount > user.WalletBalance)
        {
            return BadRequest(new { message = $"Số dư Tài khoản chính ({user.WalletBalance:N0} đ) không đủ để rút {request.Amount:N0} đ. (Không thể rút từ Tài khoản khuyến mãi)" });
        }

        var bankName = (request.BankName ?? "").Trim();
        var accountNumber = (request.BankAccountNumber ?? "").Trim();
        var accountHolder = (request.AccountHolderName ?? "").Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(bankName) || string.IsNullOrWhiteSpace(accountNumber) || string.IsNullOrWhiteSpace(accountHolder))
        {
            return BadRequest(new { message = "Vui lòng nhập đầy đủ Ngân hàng nhận, Số tài khoản và Tên chủ tài khoản." });
        }

        // Trừ tạm thời khỏi Tài khoản chính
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
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
                ?? User.FindFirst("role")?.Value;
        if (role != "Admin")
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

    // 2.0d [ADMIN] Phê duyệt yêu cầu rút tiền -> Thành công
    [HttpPut("withdrawals/{id}/approve")]
    [Authorize]
    public async Task<IActionResult> ApproveWithdrawal(int id)
    {
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
                ?? User.FindFirst("role")?.Value;
        if (role != "Admin")
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền duyệt rút tiền." });

        var txn = await _context.PackageTransactions
            .FirstOrDefaultAsync(t => t.Id == id && t.PackageId == "wallet_withdraw");
        if (txn == null) return NotFound(new { message = "Không tìm thấy yêu cầu rút tiền này." });

        if (!string.Equals(txn.Status, "Chờ duyệt", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = $"Yêu cầu này đã được xử lý trước đó (Trạng thái: {txn.Status})." });
        }

        txn.Status = "Thành công";
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Đã phê duyệt yêu cầu rút tiền {txn.TransactionCode} ({txn.Amount:N0} đ) của {txn.UserName}.",
            transaction = txn
        });
    }

    // 2.0e [ADMIN] Từ chối yêu cầu rút tiền -> Hoàn lại tiền vào Tài khoản chính của user
    [HttpPut("withdrawals/{id}/reject")]
    [Authorize]
    public async Task<IActionResult> RejectWithdrawal(int id, [FromBody] RejectWithdrawalRequest? request)
    {
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
                ?? User.FindFirst("role")?.Value;
        if (role != "Admin")
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền từ chối rút tiền." });

        var txn = await _context.PackageTransactions
            .FirstOrDefaultAsync(t => t.Id == id && t.PackageId == "wallet_withdraw");
        if (txn == null) return NotFound(new { message = "Không tìm thấy yêu cầu rút tiền này." });

        if (!string.Equals(txn.Status, "Chờ duyệt", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = $"Yêu cầu này đã được xử lý trước đó (Trạng thái: {txn.Status})." });
        }

        User? targetUser = null;
        if (txn.UserId.HasValue)
        {
            targetUser = await _context.Users.FindAsync(txn.UserId.Value);
        }
        if (targetUser == null && !string.IsNullOrWhiteSpace(txn.UserEmail))
        {
            var emailLower = txn.UserEmail.ToLower();
            targetUser = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == emailLower);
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

        var caller = await _context.Users.FindAsync(userId.Value);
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
        if (!isAdmin && txn.PackageId != "wallet_topup" && !CanUserBuyPackages(caller))
        {
            return StatusCode(403, new
            {
                message = "Chỉ tài khoản có vai trò mua gói dịch vụ (Người bán, Cho thuê, Môi giới) hoặc Quản trị viên mới có quyền xem/xuất hóa đơn gói."
            });
        }

        // Bổ sung thông tin khách hàng từ bảng Users (nếu có)
        User? buyerUser = null;
        if (txn.UserId.HasValue)
        {
            buyerUser = await _context.Users.FindAsync(txn.UserId.Value);
        }
        if (buyerUser == null && !string.IsNullOrWhiteSpace(txn.UserEmail))
        {
            var emailLower = txn.UserEmail.ToLower();
            buyerUser = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == emailLower);
        }

        int addedPushes = txn.AddedPushes > 0 ? txn.AddedPushes : ResolvePackagePushes(txn.PackageId);
        long totalAmount = txn.Amount;
        long subTotal = (long)Math.Round(totalAmount / 1.1m, MidpointRounding.AwayFromZero);
        long vatAmount = totalAmount - subTotal;

        var invoiceNumber = $"INV-{txn.CreatedAt:yyyyMMdd}-{txn.Id:D4}";

        string durationLabel = txn.IsRetail
            ? "Vĩnh viễn (Không giới hạn thời gian)"
            : (txn.PackageName.Contains("(6 tháng)", StringComparison.OrdinalIgnoreCase)
                ? "180 ngày (6 tháng) kể từ ngày kích hoạt"
                : (txn.PackageName.Contains("(3 tháng)", StringComparison.OrdinalIgnoreCase)
                    ? "90 ngày (3 tháng) kể từ ngày kích hoạt"
                    : "30 ngày (1 tháng) kể từ ngày kích hoạt"));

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

        var user = await _context.Users.FindAsync(userId.Value);
        if (user == null) return NotFound();

        // Chỉ tài khoản có quyền đăng tin mới được mua gói dịch vụ
        if (!CanUserBuyPackages(user))
        {
            return StatusCode(403, new
            {
                message = "Gói dịch vụ hội viên chỉ dành riêng cho tài khoản có quyền đăng tin (Người bán, Cho thuê, Môi giới). Tài khoản Người mua, Người thuê hoặc Quản trị viên không thể mua các gói dịch vụ này."
            });
        }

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

        // Hỗ trợ thanh toán trực tiếp bằng Số dư Tài khoản (ưu tiên trừ TK Khuyến mãi trước, TK Chính sau)
        var paymentMethod = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "VNPAY QR" : request.PaymentMethod.Trim();
        bool payByWallet = paymentMethod.Equals("WALLET", StringComparison.OrdinalIgnoreCase)
            || paymentMethod.Contains("Số dư", StringComparison.OrdinalIgnoreCase)
            || paymentMethod.Contains("Ví BĐS", StringComparison.OrdinalIgnoreCase);

        if (payByWallet)
        {
            long totalBalance = user.WalletBalance + user.PromoBalance;
            if (totalBalance < packagePrice)
            {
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

        // Cập nhật lượt đẩy tin và gói dịch vụ người dùng
        if (!isRetail || user.CurrentPackage == "Thành viên thường" || string.IsNullOrEmpty(user.CurrentPackage))
        {
            user.CurrentPackage = packageName;
        }
        user.RemainingPushes += addedPushes;

        // Ghi nhận giao dịch vào Database (bảng PackageTransactions)
        var txnCode = $"PAY-{DateTime.UtcNow:MMddHHmm}{Random.Shared.Next(10, 99)}";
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
            CreatedAt = DateTime.UtcNow,
            IsRetail = isRetail,
            Status = "Thành công"
        };

        _context.PackageTransactions.Add(txn);
        await _context.SaveChangesAsync();

        var expiresAt = isRetail ? (DateTime?)null : txn.CreatedAt.AddDays(durationMonths * 30);
        var successMsg = isRetail
            ? $"Đăng ký gói thành công qua {paymentMethod}! Đã cộng thêm {addedPushes} lượt đẩy tin ({displayPackageName})."
            : $"Đăng ký gói thành công! Tài khoản đã được nâng cấp lên '{displayPackageName}' và cộng thêm {addedPushes} lượt đẩy tin.";

        return Ok(new
        {
            success = true,
            message = successMsg,
            currentPackage = user.CurrentPackage,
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
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
                ?? User.FindFirst("role")?.Value;
        if (role != "Admin")
            return StatusCode(403, new { message = "Chỉ Quản trị viên mới có quyền xem doanh thu hệ thống" });

        long basicRevenue = 0, standardRevenue = 0, premiumRevenue = 0;
        int basicCount = 0, standardCount = 0, premiumCount = 0;

        long pushSingleRevenue = 0, pushQuick3Revenue = 0, pushWeekendRevenue = 0, pushOwner10Revenue = 0;
        int pushSingleCount = 0, pushQuick3Count = 0, pushWeekendCount = 0, pushOwner10Count = 0;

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
            }
        }

        long monthlyRevenue = basicRevenue + standardRevenue + premiumRevenue;
        int monthlyCount = basicCount + standardCount + premiumCount;

        long retailRevenue = pushSingleRevenue + pushQuick3Revenue + pushWeekendRevenue + pushOwner10Revenue;
        int retailCount = pushSingleCount + pushQuick3Count + pushWeekendCount + pushOwner10Count;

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
