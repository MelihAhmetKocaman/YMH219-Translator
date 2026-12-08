using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using Translator.Models;

namespace Translator.Services;

/// <summary>Kullanıcıya gösterilebilecek, anlaşılır mesaj taşıyan çeviri hatası.</summary>
public class CeviriException : Exception
{
    public CeviriException(string mesaj, Exception ic = null) : base(mesaj, ic) { }
}

/// <summary>
/// MyMemory çeviri API'si ile çeviri yapan servis (ücretsiz, anahtar gerektirmez).
/// İstek: GET https://api.mymemory.translated.net/get?q=METIN&amp;langpair=tr|en
/// Tüm ağ, zaman aşımı ve JSON ayrıntıları bu sınıfta kapsüllenir; form yalnızca CevirAsync'i çağırır.
/// </summary>
public class CeviriServisi
{
    /// <summary>MyMemory tek istekte en fazla 500 karakter kabul eder.</summary>
    public const int EnFazlaKarakter = 500;

    private const string VarsayilanApiAdresi = "https://api.mymemory.translated.net/get";

    // HttpClient tek örnek olarak yeniden kullanılır (her istekte yeni nesne açmak bağlantıları tüketir)
    private static readonly HttpClient Istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

    private readonly string _eposta;
    private readonly string _apiAdresi;

    /// <param name="eposta">
    /// İsteğe bağlı. MyMemory'ye e-posta verilirse günlük ücretsiz kota artar (5.000 → 50.000 karakter).
    /// Kaynak koda yazılmaz, yerel ayarlar.json dosyasından okunur.
    /// </param>
    /// <param name="apiAdresi">İsteğe bağlı. Boşsa varsayılan MyMemory adresi kullanılır.</param>
    public CeviriServisi(string eposta = null, string apiAdresi = null)
    {
        _eposta = string.IsNullOrWhiteSpace(eposta) ? null : eposta.Trim();
        _apiAdresi = string.IsNullOrWhiteSpace(apiAdresi) ? VarsayilanApiAdresi : apiAdresi.Trim();
    }

    public string ServisAdi => "MyMemory (" +
        (Uri.TryCreate(_apiAdresi, UriKind.Absolute, out Uri u) ? u.Host : _apiAdresi) + ")";

    public async Task<CeviriKaydi> CevirAsync(string metin, Dil kaynak, Dil hedef, CancellationToken iptal = default)
    {
        // 1) Girdi kontrolleri: ağa gitmeden önce yakalanabilecek hatalar
        if (string.IsNullOrWhiteSpace(metin))
            throw new CeviriException("Lütfen çevrilecek bir metin girin.");
        if (metin.Length > EnFazlaKarakter)
            throw new CeviriException($"Metin çok uzun ({metin.Length} karakter). En fazla {EnFazlaKarakter} karakter çevrilebilir.");
        if (kaynak == null || hedef == null)
            throw new CeviriException("Lütfen kaynak ve hedef dili seçin.");
        if (kaynak.Equals(hedef))
            throw new CeviriException("Kaynak ve hedef dil aynı olamaz.");

        // 2) İstek adresi (metin URL'ye uygun biçimde kodlanır)
        string adres = $"{_apiAdresi}?q={Uri.EscapeDataString(metin.Trim())}&langpair={kaynak.Kod}|{hedef.Kod}";
        if (_eposta != null)
            adres += "&de=" + Uri.EscapeDataString(_eposta);

        // 3) Asenkron istek: await sırasında arayüz iş parçacığı serbest kalır, form donmaz
        string json;
        try
        {
            using HttpResponseMessage cevap = await Istemci.GetAsync(adres, iptal);

            if (cevap.StatusCode == (HttpStatusCode)429)
                throw new CeviriException("Çeviri servisine çok fazla istek gönderildi. Biraz bekleyip tekrar deneyin.");
            if (!cevap.IsSuccessStatusCode)
                throw new CeviriException($"Çeviri servisi hata döndürdü (HTTP {(int)cevap.StatusCode}). Daha sonra tekrar deneyin.");

            json = await cevap.Content.ReadAsStringAsync(iptal);
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            throw; // Kullanıcı iptal etti: form bunu ayrıca ele alır
        }
        catch (TaskCanceledException ex)
        {
            throw new CeviriException("Çeviri servisi zamanında cevap vermedi (zaman aşımı). İnternet bağlantınızı kontrol edin.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new CeviriException("Çeviri servisine bağlanılamadı. İnternet bağlantınızı kontrol edin.\n\nAyrıntı: " + ex.Message, ex);
        }

        // 4) JSON cevabını çözümle
        return CevabiCozumle(json, metin.Trim(), kaynak, hedef);
    }

    /// <summary>
    /// MyMemory cevabını okur. Dikkat: servis hatalarda da HTTP 200 döner; hata, "responseStatus" alanının
    /// 200 olmamasıyla anlaşılır. Bu alan başarılı cevapta sayı (200), hatalı cevapta metin ("403") olabildiği için
    /// sabit bir sınıfa dönüştürmek yerine JsonDocument ile alan alan okunur.
    /// </summary>
    private static CeviriKaydi CevabiCozumle(string json, string metin, Dil kaynak, Dil hedef)
    {
        try
        {
            using JsonDocument belge = JsonDocument.Parse(json);
            JsonElement kok = belge.RootElement;

            int durum = SayiOku(kok, "responseStatus") ?? 0;
            string ayrinti = kok.TryGetProperty("responseDetails", out JsonElement a) && a.ValueKind == JsonValueKind.String
                ? a.GetString() : string.Empty;

            if (kok.TryGetProperty("quotaFinished", out JsonElement kota) && kota.ValueKind == JsonValueKind.True)
                throw new CeviriException("Günlük ücretsiz çeviri kotası doldu. Yarın tekrar deneyin veya ayarlar.json dosyasına e-posta ekleyin.");

            if (durum != 200)
                throw new CeviriException(HataMesajiniTurkcelestir(ayrinti, durum));

            if (!kok.TryGetProperty("responseData", out JsonElement veri) ||
                !veri.TryGetProperty("translatedText", out JsonElement ceviri) ||
                ceviri.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(ceviri.GetString()))
            {
                throw new CeviriException("Çeviri servisi boş bir cevap döndürdü.");
            }

            double? eslesme = null;
            if (veri.TryGetProperty("match", out JsonElement m) && m.ValueKind == JsonValueKind.Number)
                eslesme = m.GetDouble();

            return new CeviriKaydi
            {
                KaynakMetin = metin,
                CeviriMetni = WebUtility.HtmlDecode(ceviri.GetString()), // &#39; gibi HTML kodlarını düzelt
                KaynakDilKodu = kaynak.Kod,
                HedefDilKodu = hedef.Kod,
                EslesmeOrani = eslesme,
                Zaman = DateTime.Now
            };
        }
        catch (JsonException ex)
        {
            throw new CeviriException("Çeviri servisinden beklenmeyen (geçersiz JSON) bir cevap geldi.", ex);
        }
    }

    /// <summary>Alan sayı da olsa ("200") metin de olsa ("403") tam sayıya çevirir.</summary>
    private static int? SayiOku(JsonElement kok, string alan)
    {
        if (!kok.TryGetProperty(alan, out JsonElement deger))
            return null;
        if (deger.ValueKind == JsonValueKind.Number && deger.TryGetInt32(out int sayi))
            return sayi;
        if (deger.ValueKind == JsonValueKind.String &&
            int.TryParse(deger.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int metinSayi))
            return metinSayi;
        return null;
    }

    private static string HataMesajiniTurkcelestir(string ayrinti, int durum)
    {
        string buyuk = (ayrinti ?? string.Empty).ToUpperInvariant();
        if (buyuk.Contains("INVALID TARGET LANGUAGE") || buyuk.Contains("INVALID SOURCE LANGUAGE"))
            return "Seçilen dil çeviri servisi tarafından desteklenmiyor.";
        if (buyuk.Contains("QUERY LENGTH LIMIT"))
            return $"Metin çok uzun. En fazla {EnFazlaKarakter} karakter çevrilebilir.";
        if (buyuk.Contains("USED ALL AVAILABLE FREE TRANSLATIONS") || buyuk.Contains("QUOTA"))
            return "Günlük ücretsiz çeviri kotası doldu. Yarın tekrar deneyin veya ayarlar.json dosyasına e-posta ekleyin.";

        return $"Çeviri servisi isteği kabul etmedi (kod {durum})." +
               (string.IsNullOrWhiteSpace(ayrinti) ? string.Empty : "\n\nServis mesajı: " + ayrinti);
    }
}
