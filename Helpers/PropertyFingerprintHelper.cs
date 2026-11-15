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
    /// Chuẩn hóa chuỗi: chữ thường, bỏ dấu, bỏ ký tự đặc biệt, thu gọn khoảng trắng
    /// </summary>
    public static string CleanString(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var noDiacritics = RemoveDiacritics(text).ToLowerInvariant();
        // Thay thế ký tự đặc biệt bằng khoảng trắng, chỉ giữ chữ cái và số
        var alphaNumeric = Regex.Replace(noDiacritics, @"[^a-z0-9\s]", " ");
        // Thu gọn nhiều khoảng trắng thành 1
        var singleSpaced = Regex.Replace(alphaNumeric, @"\s+", " ").Trim();
        return singleSpaced;
    }

    /// <summary>
    /// Sinh mã băm định danh PropertyFingerprint duy nhất cho một thực thể BĐS vật lý.
    /// Tổ hợp: [City] + [District] + [Address] + [Math.Round(Area)] + [Bedrooms]
    /// Định danh này dùng chung cho cả tin Bán và tin Cho thuê của cùng một bất động sản.
    /// </summary>
    public static string GenerateFingerprint(string? city, string? district, string? address, double? area, int? bedrooms)
    {
        var cleanCity = CleanString(city ?? "");
        var cleanDistrict = CleanString(district ?? "");
        var cleanAddress = CleanString(address ?? "");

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
