using System.Security.Cryptography;
using System.Text;

namespace EtlPipeline.App.Security;

public static class PiiMasker
{
    public static string MaskEmail(string email)
    {
        var trimmed = email.Trim();
        var atIndex = trimmed.IndexOf('@');
        if (atIndex <= 1) return "***";
        var local = trimmed[..atIndex];
        var domain = trimmed[(atIndex + 1)..];
        return $"{local[0]}***{local[^1]}@{domain}";
    }

    public static string MaskAccount(string account)
    {
        var digits = new string(account.Where(char.IsLetterOrDigit).ToArray());
        if (digits.Length <= 4) return "****";
        return $"{new string('*', digits.Length - 4)}{digits[^4..]}";
    }

    public static string Sha256Hex(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexStringLower(bytes);
    }
}
