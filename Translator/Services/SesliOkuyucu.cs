using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechSynthesis;

namespace Translator.Services;

/// <summary>
/// Çevrilen metni hedef dilin sesiyle okur (Windows'un yerleşik metin okuma sesleri).
/// Hedef dil için yüklü ses yoksa kullanıcıya bildirilir.
/// </summary>
public sealed class SesliOkuyucu : IDisposable
{
    private readonly SpeechSynthesizer _sentezleyici = new SpeechSynthesizer();
    private readonly MediaPlayer _oynatici = new MediaPlayer();

    /// <summary>Bu dil için bilgisayarda yüklü bir ses var mı?</summary>
    public static bool SesVarMi(string dilKodu) => SesBul(dilKodu) != null;

    public async Task OkuAsync(string metin, string dilKodu)
    {
        if (string.IsNullOrWhiteSpace(metin))
            throw new InvalidOperationException("Okunacak metin yok.");

        VoiceInformation ses = SesBul(dilKodu)
            ?? throw new InvalidOperationException(
                $"Bu dil ({dilKodu}) için bilgisayarda yüklü metin okuma sesi yok.\n" +
                "Ayarlar > Saat ve dil > Konuşma > Ses ekle bölümünden yükleyebilirsiniz.");

        Durdur();
        _sentezleyici.Voice = ses;
        SpeechSynthesisStream akis = await _sentezleyici.SynthesizeTextToStreamAsync(metin);
        _oynatici.Source = MediaSource.CreateFromStream(akis, akis.ContentType);
        _oynatici.Play();
    }

    public void Durdur()
    {
        _oynatici.Pause();
        _oynatici.Source = null;
    }

    /// <summary>"zh-CN" gibi kodlar için önce tam eşleşme, sonra yalnızca dil kısmı ("zh") aranır.</summary>
    private static VoiceInformation SesBul(string dilKodu)
    {
        try
        {
            string kisa = dilKodu.Split('-')[0];
            return SpeechSynthesizer.AllVoices.FirstOrDefault(v => v.Language.Equals(dilKodu, StringComparison.OrdinalIgnoreCase))
                ?? SpeechSynthesizer.AllVoices.FirstOrDefault(v => v.Language.StartsWith(kisa + "-", StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception)
        {
            return null; // Konuşma bileşeni yoksa
        }
    }

    public void Dispose()
    {
        _oynatici.Dispose();
        _sentezleyici.Dispose();
    }
}
