using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Danışman atama kuralı: danışman, rolü Danışman ya da Bölüm Başkanı olan ve öğrencinin bölümünden bir kullanıcıdır.
// Danışman atama formu ve örnek veri aynı kuralı kullanır.
public static class AdvisorRules
{
    public static bool CanAdvise(User user, int studentDepartmentId)
    {
        var isAdvisorRole = user.Role == UserRole.Advisor || user.Role == UserRole.DepartmentHead;
        return isAdvisorRole && user.DepartmentId == studentDepartmentId;
    }
}
