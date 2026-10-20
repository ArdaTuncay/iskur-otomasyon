namespace IskurOtomasyon.Models;

// Kullanıcının rolü (kişi başına tek rol). Sayılar veritabanında saklanır; mevcut 0 ve 1 değişmesin diye yeni roller sona eklendi.
public enum UserRole
{
    Student = 0,          // Öğrenci
    Staff = 1,            // Fakülte Yönetimi: Dekanlık ve Fakülte Sekreterliği
    DepartmentHead = 2,   // Bölüm Başkanı
    Advisor = 3           // Danışman öğretim elemanı
}

// 1. Öğretim = 1, 2. Öğretim = 2 (tasarımdaki etiketlerle aynı sayılar)
public enum EducationType
{
    First = 1,
    Second = 2
}

// Gün seçimi ve izin/mazeret talebi aynı üç durumu kullanır
public enum ApprovalStatus
{
    Pending,
    Approved,
    Rejected
}

// İzin/mazeret talebinin türü
public enum RequestType
{
    Leave,   // İzin: önceden planlanan
    Excuse   // Mazeret: beklenmedik, tek gün
}

// Özel günün türü: resmi tatil ya da muafiyet
public enum HolidayKind
{
    OfficialHoliday,   // Resmi tatil
    Exemption          // Muafiyet
}

// Öğrencinin programa katılımının nasıl bittiği
public enum ProgramEndKind
{
    Completed,   // Tamamladı
    Left,        // Ayrıldı
    Dismissed    // İlişik kesildi
}
