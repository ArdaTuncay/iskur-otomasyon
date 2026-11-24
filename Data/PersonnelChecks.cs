using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Personel hesabı ekleme/düzenleme kontrolleri (Kayıtlı moddaki form ve OBİS'li moddaki "OBİS'ten getir" formu ortak kullanır):
// biçim (UserFormRules), sicil numarasının tekliği, kendi rolünü değiştirememe, sorumlu personelin öğrencileri, bölüm ve
// bölümün tek birim yetkilisi. Hata yoksa null.
public static class PersonnelChecks
{
    public static async Task<string?> ValidateAsync(AppDbContext db, UserFormViewModel form, User? existing, int myId)
    {
        var error = UserFormRules.Validate(form.FullName, form.LoginNo, form.Email, form.Role, form.DepartmentId);
        if (error != null) return error;

        // Kendi rolünü değiştiren kişi yetkisini kaybedip kendini dışarıda bırakmasın
        if (existing != null && existing.Id == myId && form.Role != existing.Role) return "Kendi rolünüzü değiştiremezsiniz.";

        var ownId = existing?.Id;
        var loginNo = form.LoginNo!.Trim();
        if (await db.Users.AnyAsync(u => u.Role != UserRole.Student && u.LoginNo == loginNo && u.Id != ownId))
        {
            return "Bu sicil numarasıyla kayıtlı başka bir personel var.";
        }
        // Öğrencisi olan danışman Fakülte Yönetimi'ne ya da başka bölüme geçirilemez: öğrencinin danışmanı bölümünden olmalı
        if (existing != null && await db.AdvisorAssignments.AnyAsync(a => a.AdvisorUserId == existing.Id && a.EndDate == null))
        {
            var stillAdvisor = form.Role != UserRole.Staff && form.DepartmentId == existing.DepartmentId;
            if (!stillAdvisor) return "Bu kişinin sorumlu personeli olduğu öğrenciler var; önce bu öğrencilere başka sorumlu personel atanmalı.";
        }
        if (form.Role == UserRole.Staff) return null;

        if (!await db.Departments.AnyAsync(d => d.Id == form.DepartmentId)) return "Birim yetkilisi ve sorumlu personel için bölümü seçin.";
        if (form.Role == UserRole.DepartmentHead)
        {
            var head = await db.Users.FirstOrDefaultAsync(u => u.Role == UserRole.DepartmentHead && u.DepartmentId == form.DepartmentId && u.Id != ownId);
            if (head != null) return $"Bu bölümün zaten bir başkanı var: {head.FullName}.";
        }
        return null;
    }
}
