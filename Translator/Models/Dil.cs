namespace Translator.Models;

/// <summary>Çeviri yapılabilecek bir dil: ISO kodu (API'ye gönderilen) ve Türkçe adı (arayüzde gösterilen).</summary>
public class Dil
{
    public Dil(string kod, string ad)
    {
        Kod = kod;
        Ad = ad;
    }

    /// <summary>ISO 639-1 dil kodu, ör. "tr", "en".</summary>
    public string Kod { get; }

    public string Ad { get; }

    public override string ToString() => $"{Ad} ({Kod})";

    public override bool Equals(object obj) => obj is Dil diger && diger.Kod == Kod;
    public override int GetHashCode() => Kod.GetHashCode();

    /// <summary>Arayüzdeki hazır dil listesi.</summary>
    public static readonly IReadOnlyList<Dil> HazirListe = new List<Dil>
    {
        new Dil("tr", "Türkçe"),
        new Dil("en", "İngilizce"),
        new Dil("de", "Almanca"),
        new Dil("fr", "Fransızca"),
        new Dil("es", "İspanyolca"),
        new Dil("it", "İtalyanca"),
        new Dil("ru", "Rusça"),
        new Dil("ar", "Arapça"),
        new Dil("ja", "Japonca"),
        new Dil("zh-CN", "Çince (Basitleştirilmiş)"),
        new Dil("lt", "Litvanca"),
        new Dil("nl", "Felemenkçe"),
        new Dil("pt", "Portekizce"),
        new Dil("el", "Yunanca")
    };

    public static Dil KoddanBul(string kod) =>
        HazirListe.FirstOrDefault(d => string.Equals(d.Kod, kod, StringComparison.OrdinalIgnoreCase))
        ?? new Dil(kod, kod);
}
