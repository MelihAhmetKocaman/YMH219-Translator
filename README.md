# YMH219 – Çok Dilli Sözlük ve Çeviri Uygulaması (API)

Kullanıcının seçtiği kaynak dilden hedef dile metin çeviren bir Windows Forms uygulaması. Çeviri, internet üzerindeki
**MyMemory** çeviri API'sine **asenkron** (async/await) istek gönderilerek yapılır; istek sürerken arayüz donmaz.
Ağ veya servis hatalarında uygulama kapanmaz, kullanıcıya anlaşılır bir Türkçe mesaj gösterilir.

> YMH219 Nesne Tabanlı Programlama – Ek Ödev 8

## Kullanılan Teknolojiler

| Teknoloji | Açıklama |
|---|---|
| C# / .NET 8 | `net8.0-windows10.0.19041.0` |
| Windows Forms | Arayüz (kodla oluşturulan form) |
| `System.Net.Http.HttpClient` | API isteği (tek, paylaşılan örnek; 15 sn zaman aşımı) |
| `System.Text.Json` (`JsonDocument`) | API cevabının çözümlenmesi, geçmişin JSON olarak saklanması |
| `Windows.Media.SpeechSynthesis` (WinRT) | Çeviriyi hedef dilin sesiyle okuma (isteğe bağlı özellik) |
| **MyMemory Translation API** | `https://api.mymemory.translated.net/get` – ücretsiz, **API anahtarı gerektirmez** |

**Ek NuGet paketi yoktur**; kullanılan tüm kütüphaneler .NET ve Windows SDK ile birlikte gelir.

### Neden MyMemory?
- Ücretsizdir ve **anahtar istemez**. Bu sayede depoya gizli bilgi konma riski yoktur.
- Basit bir `GET` isteğiyle çalışır: `?q=METİN&langpair=tr|en`
- İsteğe bağlı olarak bir e-posta adresi (`de=` parametresi) verilirse günlük kota artar. Bu adres kaynak koda
  yazılmaz; yerel `ayarlar.json` dosyasından okunur ve bu dosya `.gitignore` ile depodan hariç tutulur.

## Kurulum ve Çalıştırma

Gereksinimler: Windows 10/11, .NET 8 SDK (veya daha yeni), internet bağlantısı.

```bash
git clone https://github.com/MelihAhmetKocaman/YMH219-Translator.git
cd YMH219-Translator
dotnet run --project Translator
```

Visual Studio ile: `Translator.sln` dosyasını açıp **F5** ile başlatın.

### (İsteğe bağlı) Yerel ayar dosyası
`Translator/ayarlar.ornek.json` dosyasını kopyalayıp **`ayarlar.json`** adıyla programın çalıştığı klasöre
(`Translator/bin/Debug/net8.0-windows10.0.19041.0/`) koyun:

```json
{
  "MyMemoryEposta": "sizin@epostaniz.com",
  "ApiAdresi": ""
}
```

| Alan | Açıklama |
|---|---|
| `MyMemoryEposta` | Boş bırakılabilir. Doldurulursa günlük ücretsiz çeviri kotası artar. |
| `ApiAdresi` | Boş bırakılırsa varsayılan MyMemory adresi kullanılır. Hata yönetimini denemek için erişilemeyen bir adres (ör. `https://api.mymemory.invalid/get`) yazılabilir. |

`ayarlar.json` kişisel bilgi içerebileceği için **depoya yüklenmez** (`.gitignore`).

## Özellikler

**Zorunlu özellikler**
- Kaynak ve hedef dil seçimi (hazır dil menüsü: Türkçe, İngilizce, Almanca, Fransızca, İspanyolca, İtalyanca, Rusça,
  Arapça, Japonca, Çince, Litvanca, Felemenkçe, Portekizce, Yunanca)
- Metin girişi ve **asenkron** API isteği. İstek sürerken pencere taşınabilir, ilerleme çubuğu döner, **İptal** düğmesi çalışır.
- Çevirinin ayrı bir kutuda gösterilmesi (ve MyMemory'nin verdiği eşleşme oranı)
- **Hata yönetimi.** Uygulama hiçbir durumda kapanmaz; durum çubuğunda ve mesaj kutusunda Türkçe açıklama gösterilir:
  - İnternet yok / sunucuya ulaşılamıyor (`HttpRequestException`)
  - Zaman aşımı (`TaskCanceledException`)
  - HTTP hata kodları (ör. 429 çok fazla istek, 5xx)
  - Servisin cevap gövdesinde döndürdüğü hatalar (MyMemory hatalarda da HTTP 200 döner; `responseStatus` alanı kontrol edilir)
  - Günlük kota dolması (`quotaFinished`)
  - Geçersiz JSON cevabı
  - Girdi hataları: boş metin, 500 karakter sınırı, aynı kaynak/hedef dil
- Çeviri işlemi ayrı bir servis sınıfında kapsüllenmiştir (**`CeviriServisi`**); form yalnızca `CevirAsync` metodunu çağırır.

**İsteğe bağlı özellikler**
- **Çeviri geçmişi** listesi (en yeni üstte). Tıklanan kayıt dilleriyle birlikte geri yüklenir.
- Geçmiş `%APPDATA%\YMH219-Translator\gecmis.json` dosyasında saklanır, uygulama yeniden açıldığında yüklenir.
- **Geçmişi Kaydet (.txt)**: geçmiş okunabilir bir metin dosyasına aktarılır.
- **Sesli Oku**: çeviri, hedef dil için Windows'ta yüklü metin okuma sesiyle okunur. Ses yoksa bilgi mesajı gösterilir.
- **⇄** düğmesi: dilleri (ve varsa metinleri) yer değiştirir.
- **Kopyala**, **Temizle**, karakter sayacı (`n / 500`), **Ctrl+Enter** ile çeviri.

## Proje Yapısı

```
YMH219-Translator/
├── Translator.sln
├── Translator/
│   ├── Program.cs
│   ├── MainForm.cs              # Arayüz (yalnızca görünüm ve olaylar)
│   ├── ayarlar.ornek.json       # Örnek yerel ayar dosyası (gerçek ayarlar.json depoda yok)
│   ├── Models/
│   │   ├── Dil.cs               # Dil kodu + adı, hazır dil listesi
│   │   └── CeviriKaydi.cs       # Bir çeviri kaydı (geçmiş için)
│   └── Services/
│       ├── CeviriServisi.cs     # MyMemory API isteği, JSON çözümleme, CeviriException
│       ├── GecmisDeposu.cs      # Geçmişi JSON'a yazma/okuma, .txt dışa aktarma
│       ├── AyarDeposu.cs        # ayarlar.json okuma
│       └── SesliOkuyucu.cs      # WinRT metin okuma
└── docs/screenshots/
```

## Ekran Görüntüleri

**1. Başarılı çeviri ve çeviri geçmişi** (Türkçe → İngilizce; geçmişte farklı dil çiftleri)

![Başarılı çeviri](docs/screenshots/ekran1.png)

**2. Ağ hatası mesajı:** çeviri servisine ulaşılamadığında uygulama kapanmaz, anlaşılır bir uyarı gösterilir.

![Ağ hatası](docs/screenshots/ekran2.png)

> Not: Bu ekran görüntüsünde bağlantı hatası, `ayarlar.json` içindeki `ApiAdresi` erişilemeyen bir adrese
> (`api.mymemory.invalid`) yönlendirilerek oluşturulmuştur. İnternet bağlantısı tamamen kesildiğinde de aynı
> `HttpRequestException` yakalanır ve aynı mesaj gösterilir.

## Sınırlamalar

- MyMemory tek istekte **en fazla 500 karakter** çevirir; metin kutusu da 500 karakterle sınırlıdır.
- Anahtarsız kullanımda **günlük ücretsiz kota** sınırlıdır (yaklaşık 5.000 karakter/gün; e-posta ile yaklaşık 50.000).
  Kota dolduğunda uygulama bunu bildirir.
- Çeviriler bir çeviri belleği ve makine çevirisinden gelir. Uzun veya deyimsel ifadelerde çeviri kalitesi değişebilir.
- Otomatik dil algılama yoktur; kaynak dil kullanıcı tarafından seçilir.
- Sesli okuma yalnızca Windows'ta ilgili dilin metin okuma sesi yüklüyse çalışır.
- Uygulama yalnızca Windows'ta çalışır (Windows Forms + WinRT).

## Öğrenci Bilgileri

- **Ad Soyad:** Melih Ahmet Kocaman
- **Öğrenci No:** 250541088
- **Ders:** YMH219 Nesne Tabanlı Programlama – Fırat Üniversitesi
