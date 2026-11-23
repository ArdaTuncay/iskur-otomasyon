using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Aylık planın onay durumunun ekrandaki adı ve çip rengi (Çalışma Planı > Geçmiş, Çalışma tablosu, plan düzenleme)
public static class ApprovalChip
{
    public static (string Label, string ChipClass) For(ApprovalStatus status)
    {
        if (status == ApprovalStatus.Approved) return ("Onaylandı", "chip--success");
        if (status == ApprovalStatus.Rejected) return ("Reddedildi", "chip--error");
        return ("Bekliyor", "chip--warning");
    }
}
