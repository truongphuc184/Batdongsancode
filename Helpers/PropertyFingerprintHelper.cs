using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Batdongsancode.Helpers;

public static class PropertyFingerprintHelper
{
    /// <summary>
    /// Loại bỏ dấu tiếng Việt chuẩn Unicode FormD
    /// </summary>
    public static string RemoveDiacritics(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        // Xử lý riêng ký tự đ/Đ trong tiếng Việt
        text = text.Replace('đ', 'd').Replace('Đ', 'd');

        var normalizedString = text.Normalize(NormalizationForm.FormD);
        var stringBuilder = new StringBuilder();

        foreach (var c in normalizedString)
        {
            var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
            if (unicodeCategory != UnicodeCategory.NonSpacingMark)
            {
                stringBuilder.Append(c);
            }
        }

        return stringBuilder.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Chuẩn hóa chuỗi: chữ thường, bỏ dấu, bỏ ký tự đặc biệt, loại bỏ các từ khóa hành chính/địa chỉ dư thừa
    /// (thanh pho, thi xa, thi tran, phuong, duong, huyen, quan, pho, so, xa, tp, tx, p, q, h, x)
    /// nhưng vẫn bảo toàn mã tòa/block/lô (VD: "Tòa P - 1205", "Tòa H - 1205", "Lô X") và tên phố riêng (VD: "Xã Đàn").
    /// </summary>
    public static string CleanString(string text, bool isAdminUnit = false)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var noDiacritics = RemoveDiacritics(text).ToLowerInvariant();
        // Thay thế ký tự đặc biệt bằng khoảng trắng, chỉ giữ chữ cái và số
        var alphaNumeric = Regex.Replace(noDiacritics, @"[^a-z0-9\s]", " ");
        // Thu gọn nhiều khoảng trắng thành 1 trước khi lọc cụm từ nhiều từ ("thanh pho")
        var singleSpaced = Regex.Replace(alphaNumeric, @"\s+", " ").Trim();

        // Chuẩn hóa tên viết tắt phổ biến ở cấp hành chính (Tỉnh/TP, Quận/Huyện)
        var normalized = singleSpaced;
        if (isAdminUnit)
        {
            normalized = Regex.Replace(normalized, @"\b(?:tp\s*)?hcm\b", "ho chi minh");
            normalized = Regex.Replace(normalized, @"\b(?:q|p)(\d+)\b", "$1");
            normalized = Regex.Replace(
                normalized,
                @"\b(?:thanh pho|thi xa|thi tran|phuong|duong|huyen|quan|pho|so|xa|tp|tx|p|q|h|x)\b",
                " ");
        }
        else
        {
            // Bỏ các từ khóa hành chính đầy đủ, nhưng tránh cắt tên đường riêng như "Xã Đàn"
            normalized = Regex.Replace(
                normalized,
                @"\b(?:thanh pho|thi xa|thi tran|phuong|duong|huyen|quan|pho|so|tp|tx)\b",
                " ");
            normalized = Regex.Replace(normalized, @"\bxa\b(?!\s+dan\b)", " ");
            // Chỉ bỏ ký tự viết tắt đơn (p, q, h, x) khi KHÔNG đứng sau từ chỉ tòa/block/lô/căn/tầng/khu
            normalized = Regex.Replace(
                normalized,
                @"(?<!\b(?:toa|thap|block|khu|lo|can|tang|nha|day|cong)\s)\b(?:p|q|h|x)\b(?=\s+(?:\d|[a-z]{2,}))",
                " ");
        }

        var cleaned = Regex.Replace(normalized, @"\s+", " ").Trim();
        return string.IsNullOrEmpty(cleaned) ? singleSpaced : cleaned;
    }

    /// <summary>
    /// Sinh mã băm định danh PropertyFingerprint duy nhất cho một thực thể BĐS vật lý.
    /// Tổ hợp: [City] + [District] + [Address] + [Math.Round(Area)] + [Bedrooms]
    /// Định danh này dùng chung cho cả tin Bán và tin Cho thuê của cùng một bất động sản.
    /// </summary>
    public static string GenerateFingerprint(string? city, string? district, string? address, double? area, int? bedrooms)
    {
        var cleanCity = CleanString(city ?? "", isAdminUnit: true);
        var cleanDistrict = CleanString(district ?? "", isAdminUnit: true);
        var cleanAddress = CleanString(address ?? "", isAdminUnit: false);

        var roundArea = (int)Math.Round(area ?? 0, MidpointRounding.AwayFromZero);
        var beds = bedrooms ?? 0;

        var rawCombined = $"city:{cleanCity}|district:{cleanDistrict}|address:{cleanAddress}|area:{roundArea}|bed:{beds}";

        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawCombined));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>
    /// Overload hỗ trợ tương thích ngược: Bỏ qua type để gắn kết các tin cùng thực thể BĐS
    /// </summary>
    public static string GenerateFingerprint(string? type, string? city, string? district, string? address, double? area, int? bedrooms)
    {
        return GenerateFingerprint(city, district, address, area, bedrooms);
    }
}
