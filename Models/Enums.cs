namespace IskurOtomasyon.Models;

// Kullanıcının rolü: öğrenci ya da personel
public enum UserRole
{
    Student,
    Staff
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
