using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// Öğrencinin okuduğu bölüm (Bilgisayar Mühendisliği gibi, toplam 5 tane). Aynı adla iki bölüm olamaz.
[Index(nameof(Name), IsUnique = true)]
public class Department
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}
