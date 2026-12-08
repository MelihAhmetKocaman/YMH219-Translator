namespace Translator.Models;

/// <summary>
/// Tamamlanmış bir çeviri. Geçmiş listesinde gösterilir ve JSON dosyasına kaydedilir.
/// </summary>
public class CeviriKaydi
{
    public string KaynakMetin { get; set; } = string.Empty;
    public string CeviriMetni { get; set; } = string.Empty;
    public string KaynakDilKodu { get; set; } = string.Empty;
    public string HedefDilKodu { get; set; } = string.Empty;

    /// <summary>MyMemory'nin verdiği eşleşme kalitesi (0 - 1). Bilinmiyorsa null.</summary>
    public double? EslesmeOrani { get; set; }

    public DateTime Zaman { get; set; } = DateTime.Now;

    /// <summary>Geçmiş listesinde gösterilen tek satırlık özet.</summary>
    public override string ToString()
    {
        string kisa = KaynakMetin.Replace("\r", " ").Replace("\n", " ");
        if (kisa.Length > 40) kisa = kisa.Substring(0, 40) + "…";
        return $"[{Zaman:HH:mm}] {KaynakDilKodu}→{HedefDilKodu}  {kisa}";
    }

    /// <summary>.txt dosyasına yazılan ayrıntılı biçim.</summary>
    public string AyrintiliMetin() =>
        $"[{Zaman:dd.MM.yyyy HH:mm:ss}] {Dil.KoddanBul(KaynakDilKodu).Ad} → {Dil.KoddanBul(HedefDilKodu).Ad}" + Environment.NewLine +
        $"  Kaynak : {KaynakMetin}" + Environment.NewLine +
        $"  Çeviri : {CeviriMetni}";
}
