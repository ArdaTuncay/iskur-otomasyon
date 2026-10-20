namespace IskurOtomasyon.Rules;

// Kişisel verinin listelerde maskelenmesi: T.C. ve IBAN'ın yalnız son 4 hanesi görünür. Tam hâlini öğrencinin kendisi
// ve Fakülte Yönetimi görür; Fakülte Yönetimi'nin her görüntülemesi işlem kaydına yazılır (kullanıcı kararı).
public static class PersonalDataRules
{
    // "10000000146" -> "*******0146"
    public static string MaskNationalId(string? nationalId)
    {
        if (string.IsNullOrEmpty(nationalId)) return "—";
        return new string('*', nationalId.Length - 4) + nationalId[^4..];
    }

    // "TR420006100000000012345678" -> "TR** **** **** **** **** **56 78"
    public static string MaskIban(string? iban)
    {
        if (string.IsNullOrEmpty(iban)) return "—";
        var masked = iban[..2] + new string('*', iban.Length - 6) + iban[^4..];
        return RegistrationRules.FormatIban(masked);
    }
}
