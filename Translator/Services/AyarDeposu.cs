using System.Text.Json;

namespace Translator.Services;

/// <summary>Yerel ayarlar. Kişisel bilgi içerebileceği için ayarlar.json depoya yüklenmez (.gitignore).</summary>
public class Ayarlar
{
    /// <summary>İsteğe bağlı: MyMemory günlük kotasını artırmak için e-posta adresi.</summary>
    public string MyMemoryEposta { get; set; }

    /// <summary>
    /// İsteğe bağlı: API adresini değiştirmek için (ör. hata yönetimini denemek amacıyla erişilemeyen bir adres).
    /// Boş bırakılırsa varsayılan MyMemory adresi kullanılır.
    /// </summary>
    public string ApiAdresi { get; set; }
}

/// <summary>
/// ayarlar.json dosyasını uygulama klasöründen okur. Dosya yoksa varsayılan ayarlar kullanılır;
/// örnek biçim için depodaki ayarlar.ornek.json dosyasına bakın.
/// </summary>
public static class AyarDeposu
{
    public static string DosyaYolu => Path.Combine(AppContext.BaseDirectory, "ayarlar.json");

    public static Ayarlar Yukle(out string uyari)
    {
        uyari = null;
        if (!File.Exists(DosyaYolu))
            return new Ayarlar();

        try
        {
            return JsonSerializer.Deserialize<Ayarlar>(File.ReadAllText(DosyaYolu)) ?? new Ayarlar();
        }
        catch (Exception ex) when (ex is JsonException || ex is IOException || ex is UnauthorizedAccessException)
        {
            uyari = "ayarlar.json okunamadı, varsayılan ayarlar kullanılıyor: " + ex.Message;
            return new Ayarlar();
        }
    }
}
