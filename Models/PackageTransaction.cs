using System.ComponentModel.DataAnnotations;

namespace Batdongsancode.Models;

public class PackageTransaction
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string TransactionCode { get; set; } = string.Empty;

    public int? UserId { get; set; }

    [MaxLength(150)]
    public string UserName { get; set; } = string.Empty;

    [MaxLength(150)]
    public string UserEmail { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? UserPhone { get; set; }

    [Required]
    [MaxLength(50)]
    public string PackageId { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string PackageName { get; set; } = string.Empty;

    public int AddedPushes { get; set; }

    public long Amount { get; set; }

    [MaxLength(100)]
    public string PaymentMethod { get; set; } = "VNPAY QR";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [MaxLength(50)]
    public string Status { get; set; } = "Thành công";

    public bool IsRetail { get; set; }
}
