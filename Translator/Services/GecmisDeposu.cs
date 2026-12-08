using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Translator.Models;

namespace Translator.Services;

/// <summary>
/// Çeviri geçmişini JSON dosyasında saklar (uygulama kapanıp açılınca geçmiş korunur)
/// ve istenirse okunabilir .txt dosyası olarak dışa aktarır.
/// Dosya: %APPDATA%\YMH219-Translator\gecmis.json
/// </summary>
public class GecmisDeposu
{
    public const int EnFazlaKayit = 200;

    private static readonly JsonSerializerOptions JsonAyarlari = new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // Türkçe karakterler okunabilir kalsın
    };

    public GecmisDeposu()
    {
        DosyaYolu = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "YMH219-Translator", "gecmis.json");
    }

    public string DosyaYolu { get; }

    /// <summary>Geçmişi yükler. Dosya yoksa veya bozuksa boş liste döner (uygulama yine açılır).</summary>
    public List<CeviriKaydi> Yukle(out string uyari)
    {
        uyari = null;
        if (!File.Exists(DosyaYolu))
            return new List<CeviriKaydi>();

        try
        {
            string json = File.ReadAllText(DosyaYolu, Encoding.UTF8);
            return JsonSerializer.Deserialize<List<CeviriKaydi>>(json, JsonAyarlari) ?? new List<CeviriKaydi>();
        }
        catch (Exception ex) when (ex is JsonException || ex is IOException || ex is UnauthorizedAccessException)
        {
            uyari = "Çeviri geçmişi okunamadı, boş geçmişle başlanıyor.\n" + ex.Message;
            return new List<CeviriKaydi>();
        }
    }

    public void Kaydet(IEnumerable<CeviriKaydi> kayitlar)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DosyaYolu));
        File.WriteAllText(DosyaYolu, JsonSerializer.Serialize(kayitlar.Take(EnFazlaKayit).ToList(), JsonAyarlari), new UTF8Encoding(false));
    }

    /// <summary>Geçmişi kullanıcının seçtiği .txt dosyasına yazar.</summary>
    public static void TxtOlarakKaydet(string yol, IEnumerable<CeviriKaydi> kayitlar)
    {
        using var yazici = new StreamWriter(yol, false, new UTF8Encoding(true));
        yazici.WriteLine("YMH219 - Çeviri Geçmişi");
        yazici.WriteLine($"Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
        yazici.WriteLine(new string('-', 60));
        foreach (CeviriKaydi kayit in kayitlar)
        {
            yazici.WriteLine(kayit.AyrintiliMetin());
            yazici.WriteLine();
        }
    }
}
