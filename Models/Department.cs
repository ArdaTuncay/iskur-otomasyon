using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// Öğrencinin okuduğu bölüm (Bilgisayar Mühendisliği gibi, toplam 5 tane).
public class Department
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}
