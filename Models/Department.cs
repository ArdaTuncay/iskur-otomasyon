using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

public class Department
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}
