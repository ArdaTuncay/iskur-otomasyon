namespace IskurOtomasyon.Rules;

// Öğrencinin ilk girişteki kayıt formunun ve Profil > Bilgilerimi düzenle formunun kuralları.
// Hata varsa mesajı, yoksa null verir. T.C. kimlik no ve IBAN'ın kontrol haneleri de doğrulanır (yanlış yazım yakalansın).
public static class RegistrationRules
{
    public const int FirstEnrollmentYear = 1990;

    // Kayıt formunun tamamı: T.C. ve kayıt yılı + değiştirilebilen iletişim/banka bilgileri
    public static string? Validate(string? nationalId, string? iban, string? phone, string? email, int? enrollmentYear, int currentYear)
    {
        if (!IsValidNationalId(nationalId?.Trim() ?? "")) return "T.C. kimlik numarası geçersiz.";
        var contactError = ValidateContact(iban, phone, email);
        if (contactError != null) return contactError;
        if (enrollmentYear == null || enrollmentYear < FirstEnrollmentYear || enrollmentYear > currentYear)
        {
            return $"Kayıt yılı {FirstEnrollmentYear} ile {currentYear} arasında olmalı.";
        }
        return null;
    }

    // Öğrencinin Profil'den değiştirebildikleri: IBAN, cep telefonu, e-posta (kayıt formunda zorunlu)
    public static string? ValidateContact(string? iban, string? phone, string? email)
    {
        if (!IsValidIban(NormalizeIban(iban))) return "IBAN geçersiz (TR ile başlayan 26 karakter).";
        if (!IsValidPhone(NormalizePhone(phone))) return "Cep telefonu geçersiz (05XX XXX XX XX).";
        if (string.IsNullOrWhiteSpace(email)) return "E-posta zorunludur.";
        if (!EmailRules.IsValid(email.Trim())) return "E-posta adresi geçersiz.";
        return null;
    }

    // Fakülte Yönetimi'nin öğrenci düzenleme formu: alanlar boş bırakılabilir (öğrenci kayıt formunu henüz
    // doldurmamış olabilir); doluysa kayıt formundaki kurallar uygulanır
    public static string? ValidateOptional(string? nationalId, string? iban, string? phone, int? enrollmentYear, int currentYear)
    {
        if (!string.IsNullOrWhiteSpace(nationalId) && !IsValidNationalId(nationalId.Trim())) return "T.C. kimlik numarası geçersiz.";
        if (!string.IsNullOrWhiteSpace(iban) && !IsValidIban(NormalizeIban(iban))) return "IBAN geçersiz (TR ile başlayan 26 karakter).";
        if (!string.IsNullOrWhiteSpace(phone) && !IsValidPhone(NormalizePhone(phone))) return "Cep telefonu geçersiz (05XX XXX XX XX).";
        if (enrollmentYear != null && (enrollmentYear < FirstEnrollmentYear || enrollmentYear > currentYear))
        {
            return $"Kayıt yılı {FirstEnrollmentYear} ile {currentYear} arasında olmalı.";
        }
        return null;
    }

    // T.C. kimlik no: 11 rakam, ilki 0 değil. 10. hane = (tek sıradakiler × 7 − çift sıradakiler) mod 10,
    // 11. hane = ilk 10 hanenin toplamı mod 10.
    public static bool IsValidNationalId(string id)
    {
        if (id.Length != 11 || !id.All(char.IsAsciiDigit) || id[0] == '0') return false;
        var d = id.Select(c => c - '0').ToArray();
        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];
        var tenth = ((odd * 7 - even) % 10 + 10) % 10;
        var eleventh = (d.Take(10).Sum()) % 10;
        return d[9] == tenth && d[10] == eleventh;
    }

    // IBAN boşluksuz ve büyük harfle saklanır: "tr12 0006 ..." -> "TR120006..."
    public static string NormalizeIban(string? iban)
    {
        return new string((iban ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();
    }

    // Türkiye IBAN'ı: "TR" + 24 rakam. Kontrol: ilk 4 karakter sona alınır, harfler sayıya çevrilir (T=29, R=27),
    // ortaya çıkan büyük sayının 97'ye bölümünden kalan 1 olmalı. Sayı çok büyük olduğu için kalan adım adım hesaplanır.
    public static bool IsValidIban(string iban)
    {
        if (iban.Length != 26 || !iban.StartsWith("TR") || !iban.Skip(2).All(char.IsAsciiDigit)) return false;
        var rearranged = iban.Substring(4) + "2927" + iban.Substring(2, 2);
        var remainder = 0;
        foreach (var c in rearranged)
        {
            remainder = (remainder * 10 + (c - '0')) % 97;
        }
        return remainder == 1;
    }

    // Telefon yalnız rakam olarak saklanır: "0532 123 45 67", "+90 532 ..." ve "532 ..." -> "05321234567"
    public static string NormalizePhone(string? phone)
    {
        var digits = new string((phone ?? "").Where(char.IsAsciiDigit).ToArray());
        if (digits.Length == 12 && digits.StartsWith("90")) digits = digits.Substring(2);
        if (digits.Length == 10 && digits.StartsWith("5")) digits = "0" + digits;
        return digits;
    }

    public static bool IsValidPhone(string phone)
    {
        return phone.Length == 11 && phone.StartsWith("05");
    }

    // Ekranda okunur gösterim: "TR42 0006 1000 0000 0012 3456 78" (dörtlü gruplar)
    public static string FormatIban(string? iban)
    {
        if (string.IsNullOrEmpty(iban)) return "—";
        var groups = new List<string>();
        for (var i = 0; i < iban.Length; i += 4)
        {
            groups.Add(iban.Substring(i, Math.Min(4, iban.Length - i)));
        }
        return string.Join(" ", groups);
    }

    // Ekranda okunur gösterim: "0555 000 00 01"
    public static string FormatPhone(string? phone)
    {
        if (string.IsNullOrEmpty(phone) || phone.Length != 11) return phone ?? "—";
        return $"{phone[..4]} {phone[4..7]} {phone[7..9]} {phone[9..]}";
    }
}
