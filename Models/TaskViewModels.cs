namespace IskurOtomasyon.Models;

// Görevler ve notlar sayfaları: personelin sayfası (/Staff/Students/{id}/Tasks) ve öğrencinin "Görevlerim" sayfası.
// Tablo değildir. Öğrencinin sayfasında değerlendirme notları gösterilmez (kullanıcı kararı).
public class StudentTasksViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public bool CanWrite { get; set; }                 // yalnız öğrencinin güncel danışmanı yazar; diğerleri okur
    public List<TaskRow> Tasks { get; set; } = new();
    public List<NoteRow> Notes { get; set; } = new();
    public string? Saved { get; set; }
    public string? Error { get; set; }

    // Yeni görev ve yeni not formları (hata olunca yazılanlar kaybolmasın)
    public string? Title { get; set; }
    public string? Description { get; set; }
    public DateOnly? DueDate { get; set; }
    public string? NoteText { get; set; }
}

public class TaskRow
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string Dates { get; set; } = "";            // "Atandı 20 Eki · Hedef 30 Eki · Mert Danışman"
    public string Status { get; set; } = "";
    public string ChipClass { get; set; } = "";
    public bool IsCompleted { get; set; }
    public List<NoteRow> Updates { get; set; } = new();
}

// Tarihli not ya da değerlendirme satırı
public class NoteRow
{
    public string Text { get; set; } = "";
    public string Meta { get; set; } = "";             // "Ayşe Danışman · 20 Ekim 14:05"
}
