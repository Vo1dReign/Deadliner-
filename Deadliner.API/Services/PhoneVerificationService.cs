using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;

namespace Deadliner.API.Services;

public class PhoneVerificationService
{
    private readonly IMemoryCache _cache;
    private readonly ILogger<PhoneVerificationService> _logger;

    private static readonly Regex BelarusPhoneRegex = new(
        @"^(\+?375|80)(29|25|33|44|17)\d{7}$",
        RegexOptions.Compiled);

    public PhoneVerificationService(IMemoryCache cache, ILogger<PhoneVerificationService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

        public string? NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return null;

        string digits = new string(phone.Where(char.IsDigit).ToArray());

        if (digits.StartsWith("80") && digits.Length == 11)
        {
            return "+375" + digits.Substring(2);
        }
        else if (digits.StartsWith("375") && digits.Length == 12)
        {
            return "+" + digits;
        }
        else if (digits.Length == 9)
        {
            return "+375" + digits;
        }

        return phone.Trim();
    }

        public bool IsValidBelarusPhone(string? phone)
    {
        string? normalized = NormalizePhone(phone);
        if (string.IsNullOrEmpty(normalized))
            return false;

        return BelarusPhoneRegex.IsMatch(normalized);
    }

        public (bool Success, string Message, string? TestCode) SendCode(string rawPhone)
    {
        string? phone = NormalizePhone(rawPhone);
        if (string.IsNullOrEmpty(phone) || !IsValidBelarusPhone(phone))
        {
            return (false, "Неверный формат номера. Допустимый формат: +375 (XX) XXX-XX-XX", null);
        }

        string rateLimitKey = $"sms_ratelimit_{phone}";
        if (_cache.TryGetValue(rateLimitKey, out _))
        {
            return (false, "Подождите 30 секунд перед повторной отправкой кода", null);
        }

        int codeInt = RandomNumberGenerator.GetInt32(1000, 10000);
        string code = codeInt.ToString();

        string cacheKey = $"sms_code_{phone}";
        _cache.Set(cacheKey, code, TimeSpan.FromMinutes(3));
        _cache.Set(rateLimitKey, true, TimeSpan.FromSeconds(30));

        _logger.LogInformation("=================================================");
        _logger.LogInformation("📲 [SMS-ШЛЮЗ СИСТЕМЫ ДИСПЕТЧЕРИЗАЦИИ МИКМЕБЕЛЬ]");
        _logger.LogInformation("Номер получателя: {Phone}", phone);
        _logger.LogInformation("Проверочный код безопасности: {Code}", code);
        _logger.LogInformation("Срок действия: 3 минуты");
        _logger.LogInformation("=================================================");

        return (true, $"SMS-код отправлен на номер {phone}", code);
    }

        public bool VerifyCode(string rawPhone, string inputCode)
    {
        string? phone = NormalizePhone(rawPhone);
        if (string.IsNullOrEmpty(phone) || string.IsNullOrWhiteSpace(inputCode))
            return false;

        string cacheKey = $"sms_code_{phone}";
        if (_cache.TryGetValue(cacheKey, out string? expectedCode))
        {
            if (expectedCode != null && expectedCode == inputCode.Trim())
            {
                _cache.Remove(cacheKey);
                _cache.Set($"phone_verified_{phone}", true, TimeSpan.FromMinutes(15));
                return true;
            }
        }

        return false;
    }

        public bool IsPhoneVerified(string rawPhone)
    {
        string? phone = NormalizePhone(rawPhone);
        if (string.IsNullOrEmpty(phone))
            return false;

        return _cache.TryGetValue($"phone_verified_{phone}", out bool verified) && verified;
    }
}
