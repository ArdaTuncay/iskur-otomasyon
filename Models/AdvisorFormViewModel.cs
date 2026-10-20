namespace IskurOtomasyon.Models;

// Bölüm başkanının danışman atama formu: öğrenci, seçilebilecek danışmanlar ve danışman geçmişi. Tablo değildir.
public class AdvisorFormViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public int AdvisorUserId { get; set; }            // formda seçilen; güncel danışman varsa o seçili gelir

    public List<User> Options { get; set; } = new();  // bölümün danışmanları ve bölüm başkanı
    public List<AdvisorRow> Advisors { get; set; } = new();
    public string? Error { get; set; }
}
