using System.Diagnostics;
using Translator.Models;
using Translator.Services;

namespace Translator;

/// <summary>
/// Ana pencere. Yalnızca arayüzden sorumludur: çeviri CeviriServisi'ne, geçmiş GecmisDeposu'na,
/// sesli okuma SesliOkuyucu'ya devredilir.
/// </summary>
public class MainForm : Form
{
    // ---- Dil seçimi ----
    private readonly ComboBox cmbKaynak = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    private readonly ComboBox cmbHedef = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    private readonly Button btnDegistir = new() { Text = "⇄", Width = 44, Height = 30 };

    // ---- Metin alanları ----
    private readonly TextBox txtKaynak = new()
    {
        Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill,
        MaxLength = CeviriServisi.EnFazlaKarakter, Font = new Font("Segoe UI", 11F)
    };
    private readonly TextBox txtSonuc = new()
    {
        Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, ReadOnly = true,
        BackColor = Color.FromArgb(245, 248, 252), Font = new Font("Segoe UI", 11F)
    };
    private readonly Label lblSayac = new() { AutoSize = true, Dock = DockStyle.Right, Padding = new Padding(0, 4, 0, 0) };
    private readonly Label lblEslesme = new() { AutoSize = true, Dock = DockStyle.Right, Padding = new Padding(0, 4, 0, 0), ForeColor = Color.DimGray };

    // ---- Butonlar ----
    private readonly Button btnCevir = new() { Text = "Çevir  (Ctrl+Enter)", Width = 160, Height = 34, BackColor = Color.FromArgb(0, 120, 215), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
    private readonly Button btnIptal = new() { Text = "İptal", Width = 80, Height = 34, Enabled = false };
    private readonly ProgressBar prgIslem = new() { Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 30, Width = 140, Height = 18, Visible = false };
    private readonly Button btnKopyala = new() { Text = "Kopyala", Width = 90, Height = 34 };
    private readonly Button btnSesliOku = new() { Text = "🔊 Sesli Oku", Width = 135, Height = 34 };
    private readonly Button btnTemizle = new() { Text = "Temizle", Width = 90, Height = 34 };

    // ---- Geçmiş ----
    private readonly ListBox lstGecmis = new() { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true, Font = new Font("Consolas", 9.5F) };
    private readonly Button btnGecmisKaydet = new() { Text = "Geçmişi Kaydet (.txt)", Dock = DockStyle.Fill, Height = 32 };
    private readonly Button btnGecmisTemizle = new() { Text = "Geçmişi Temizle", Dock = DockStyle.Fill, Height = 32 };

    // ---- Durum çubuğu ----
    private readonly StatusStrip durumCubugu = new();
    private readonly ToolStripStatusLabel lblDurum = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel lblServis = new();

    // ---- Servisler ----
    private CeviriServisi _servis;
    private readonly GecmisDeposu _gecmisDeposu = new();
    private readonly SesliOkuyucu _okuyucu = new();
    private List<CeviriKaydi> _gecmis = new();
    private CancellationTokenSource _iptalKaynagi;
    private string _sonucDilKodu; // Sonuç kutusundaki metnin dili (sesli okuma için)

    public MainForm()
    {
        Text = "YMH219 - Çok Dilli Sözlük ve Çeviri Uygulaması";
        Font = new Font("Segoe UI", 10F);
        ClientSize = new Size(1080, 640);
        MinimumSize = new Size(900, 520);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        ArayuzuOlustur();
        OlaylariBagla();
    }

    // ================================================================= Arayüz

    private void ArayuzuOlustur()
    {
        // Üst satır: dil seçimi
        var pnlDiller = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8, 10, 8, 4), WrapContents = false };
        pnlDiller.Controls.Add(new Label { Text = "Kaynak dil:", AutoSize = true, Padding = new Padding(0, 5, 0, 0) });
        pnlDiller.Controls.Add(cmbKaynak);
        pnlDiller.Controls.Add(btnDegistir);
        pnlDiller.Controls.Add(new Label { Text = "Hedef dil:", AutoSize = true, Padding = new Padding(12, 5, 0, 0) });
        pnlDiller.Controls.Add(cmbHedef);

        // Orta: kaynak ve sonuç metinleri yan yana
        var tblMetin = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(8, 0, 4, 0) };
        tblMetin.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tblMetin.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tblMetin.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tblMetin.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        var grpKaynak = new GroupBox { Text = "Çevrilecek metin", Dock = DockStyle.Fill, Padding = new Padding(6) };
        grpKaynak.Controls.Add(txtKaynak);
        var grpSonuc = new GroupBox { Text = "Çeviri", Dock = DockStyle.Fill, Padding = new Padding(6) };
        grpSonuc.Controls.Add(txtSonuc);
        tblMetin.Controls.Add(grpKaynak, 0, 0);
        tblMetin.Controls.Add(grpSonuc, 1, 0);
        tblMetin.Controls.Add(lblSayac, 0, 1);
        tblMetin.Controls.Add(lblEslesme, 1, 1);

        // Alt: butonlar
        var pnlButonlar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(8, 6, 8, 4), WrapContents = false };
        btnCevir.FlatAppearance.BorderSize = 0;
        prgIslem.Margin = new Padding(6, 12, 12, 0);
        pnlButonlar.Controls.AddRange(new Control[] { btnCevir, btnIptal, prgIslem, btnKopyala, btnSesliOku, btnTemizle });

        var pnlSol = new Panel { Dock = DockStyle.Fill };
        pnlSol.Controls.Add(tblMetin);
        pnlSol.Controls.Add(pnlButonlar);
        pnlSol.Controls.Add(pnlDiller);

        // Sağ: geçmiş
        var grpGecmis = new GroupBox { Text = "Çeviri geçmişi (tıklayınca geri yüklenir)", Dock = DockStyle.Right, Width = 330, Padding = new Padding(6) };
        var tblGecmisButon = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 38, ColumnCount = 2 };
        tblGecmisButon.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        tblGecmisButon.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        tblGecmisButon.Controls.Add(btnGecmisKaydet, 0, 0);
        tblGecmisButon.Controls.Add(btnGecmisTemizle, 1, 0);
        grpGecmis.Controls.Add(lstGecmis);
        grpGecmis.Controls.Add(tblGecmisButon);

        durumCubugu.Items.Add(lblDurum);
        durumCubugu.Items.Add(lblServis);

        Controls.Add(pnlSol);
        Controls.Add(grpGecmis);
        Controls.Add(durumCubugu);

        // Hazır dil menüsü
        cmbKaynak.Items.AddRange(Dil.HazirListe.Cast<object>().ToArray());
        cmbHedef.Items.AddRange(Dil.HazirListe.Cast<object>().ToArray());
        cmbKaynak.SelectedItem = Dil.KoddanBul("tr");
        cmbHedef.SelectedItem = Dil.KoddanBul("en");
        SayaciGuncelle();
    }

    private void OlaylariBagla()
    {
        Load += MainForm_Load;
        FormClosing += (_, _) => { _iptalKaynagi?.Cancel(); _okuyucu.Dispose(); };

        btnCevir.Click += async (_, _) => await CevirAsync();
        btnIptal.Click += (_, _) => _iptalKaynagi?.Cancel();
        btnDegistir.Click += (_, _) => DilleriDegistir();
        btnKopyala.Click += (_, _) => Kopyala();
        btnSesliOku.Click += async (_, _) => await SesliOkuAsync();
        btnTemizle.Click += (_, _) => { txtKaynak.Clear(); txtSonuc.Clear(); lblEslesme.Text = ""; _sonucDilKodu = null; txtKaynak.Focus(); };
        btnGecmisKaydet.Click += (_, _) => GecmisiTxtKaydet();
        btnGecmisTemizle.Click += (_, _) => GecmisiTemizle();
        lstGecmis.SelectedIndexChanged += (_, _) => GecmisKaydiniYukle();
        txtKaynak.TextChanged += (_, _) => SayaciGuncelle();
    }

    private void MainForm_Load(object sender, EventArgs e)
    {
        Ayarlar ayarlar = AyarDeposu.Yukle(out string ayarUyarisi);
        _servis = new CeviriServisi(ayarlar.MyMemoryEposta, ayarlar.ApiAdresi);
        lblServis.Text = "Servis: " + _servis.ServisAdi +
                         (string.IsNullOrWhiteSpace(ayarlar.MyMemoryEposta) ? "  (anahtarsız)" : "  (e-posta ile)");

        _gecmis = _gecmisDeposu.Yukle(out string gecmisUyarisi);
        GecmisiListele();

        string uyari = ayarUyarisi ?? gecmisUyarisi;
        if (uyari != null)
            MessageBox.Show(this, uyari, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        Durum($"Hazır. Geçmişte {_gecmis.Count} kayıt var.");
        txtKaynak.Focus();
    }

    /// <summary>Ctrl+Enter ile çeviri.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Enter))
        {
            _ = CevirAsync();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ================================================================= Çeviri

    private async Task CevirAsync()
    {
        if (_iptalKaynagi != null) return; // Zaten bir istek sürüyor

        var kaynak = cmbKaynak.SelectedItem as Dil;
        var hedef = cmbHedef.SelectedItem as Dil;

        _iptalKaynagi = new CancellationTokenSource();
        MesguliyetAyarla(true);
        Durum($"Çevriliyor ({kaynak?.Kod} → {hedef?.Kod})...");
        var sure = Stopwatch.StartNew();
        string hataMesaji = null;
        MessageBoxIcon hataIkonu = MessageBoxIcon.Warning;

        try
        {
            // await: istek arka planda sürerken arayüz donmaz (pencere taşınabilir, İptal'e basılabilir)
            CeviriKaydi kayit = await _servis.CevirAsync(txtKaynak.Text, kaynak, hedef, _iptalKaynagi.Token);

            txtSonuc.Text = kayit.CeviriMetni;
            _sonucDilKodu = kayit.HedefDilKodu;
            lblEslesme.Text = kayit.EslesmeOrani.HasValue ? $"Eşleşme oranı: %{kayit.EslesmeOrani.Value * 100:0}" : "";

            _gecmis.Insert(0, kayit);
            if (_gecmis.Count > GecmisDeposu.EnFazlaKayit)
                _gecmis.RemoveAt(_gecmis.Count - 1);
            GecmisiListele();
            GecmisiDiskeYaz();

            Durum($"Çeviri tamamlandı ({sure.ElapsedMilliseconds} ms).");
        }
        catch (OperationCanceledException)
        {
            Durum("Çeviri kullanıcı tarafından iptal edildi.");
        }
        catch (CeviriException ex)
        {
            // Ağ/servis/girdi hataları: anlaşılır mesaj, uygulama kapanmaz
            Durum("Hata: " + ex.Message.Split('\n')[0]);
            hataMesaji = ex.Message;
            hataIkonu = MessageBoxIcon.Warning;
        }
        catch (Exception ex)
        {
            Durum("Beklenmeyen hata.");
            hataMesaji = "Beklenmeyen bir hata oluştu:\n" + ex.Message;
            hataIkonu = MessageBoxIcon.Error;
        }
        finally
        {
            _iptalKaynagi.Dispose();
            _iptalKaynagi = null;
            MesguliyetAyarla(false);
        }

        // Mesaj, arayüz normal duruma döndükten sonra gösterilir
        if (hataMesaji != null)
            MessageBox.Show(this, hataMesaji, "Çeviri yapılamadı", MessageBoxButtons.OK, hataIkonu);
    }

    private void MesguliyetAyarla(bool mesgul)
    {
        btnCevir.Enabled = !mesgul;
        btnIptal.Enabled = mesgul;
        prgIslem.Visible = mesgul;
        cmbKaynak.Enabled = cmbHedef.Enabled = btnDegistir.Enabled = !mesgul;
        UseWaitCursor = false; // İmleç değişmez; arayüz kullanılabilir kalır
    }

    private void DilleriDegistir()
    {
        object eskiKaynak = cmbKaynak.SelectedItem;
        cmbKaynak.SelectedItem = cmbHedef.SelectedItem;
        cmbHedef.SelectedItem = eskiKaynak;

        // Sonuç varsa metinleri de yer değiştir (ters yönde çeviri kolaylığı)
        if (!string.IsNullOrWhiteSpace(txtSonuc.Text))
        {
            string sonuc = txtSonuc.Text;
            txtSonuc.Text = txtKaynak.Text;
            txtKaynak.Text = sonuc;
            _sonucDilKodu = (cmbHedef.SelectedItem as Dil)?.Kod;
            lblEslesme.Text = "";
        }
    }

    private void SayaciGuncelle()
    {
        int n = txtKaynak.TextLength;
        lblSayac.Text = $"{n} / {CeviriServisi.EnFazlaKarakter} karakter";
        lblSayac.ForeColor = n >= CeviriServisi.EnFazlaKarakter ? Color.Firebrick : Color.DimGray;
    }

    // ================================================================= Sonuç işlemleri

    private void Kopyala()
    {
        if (string.IsNullOrWhiteSpace(txtSonuc.Text))
        {
            Durum("Kopyalanacak çeviri yok.");
            return;
        }
        try
        {
            Clipboard.SetText(txtSonuc.Text);
            Durum("Çeviri panoya kopyalandı.");
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            Durum("Pano şu an kullanılamıyor, tekrar deneyin.");
        }
    }

    private async Task SesliOkuAsync()
    {
        if (string.IsNullOrWhiteSpace(txtSonuc.Text))
        {
            Durum("Okunacak çeviri yok.");
            return;
        }
        string dil = _sonucDilKodu ?? (cmbHedef.SelectedItem as Dil)?.Kod ?? "en";
        try
        {
            btnSesliOku.Enabled = false;
            await _okuyucu.OkuAsync(txtSonuc.Text, dil);
            Durum($"Çeviri sesli okunuyor ({dil}).");
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message, "Sesli okuma", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Sesli okuma başarısız: " + ex.Message, "Sesli okuma", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            btnSesliOku.Enabled = true;
        }
    }

    // ================================================================= Geçmiş

    private void GecmisiListele()
    {
        lstGecmis.BeginUpdate();
        lstGecmis.Items.Clear();
        foreach (CeviriKaydi kayit in _gecmis)
            lstGecmis.Items.Add(kayit);
        lstGecmis.EndUpdate();
    }

    private void GecmisKaydiniYukle()
    {
        if (lstGecmis.SelectedItem is not CeviriKaydi kayit) return;

        Dil kaynak = Dil.KoddanBul(kayit.KaynakDilKodu);
        Dil hedef = Dil.KoddanBul(kayit.HedefDilKodu);
        if (kaynak != null) cmbKaynak.SelectedItem = kaynak;
        if (hedef != null) cmbHedef.SelectedItem = hedef;

        txtKaynak.Text = kayit.KaynakMetin;
        txtSonuc.Text = kayit.CeviriMetni;
        _sonucDilKodu = kayit.HedefDilKodu;
        lblEslesme.Text = kayit.EslesmeOrani.HasValue ? $"Eşleşme oranı: %{kayit.EslesmeOrani.Value * 100:0}" : "";
        Durum($"Geçmişten yüklendi ({kayit.Zaman:dd.MM.yyyy HH:mm}).");
    }

    private void GecmisiDiskeYaz()
    {
        try
        {
            _gecmisDeposu.Kaydet(_gecmis);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            Durum("Geçmiş dosyaya yazılamadı: " + ex.Message);
        }
    }

    private void GecmisiTxtKaydet()
    {
        if (_gecmis.Count == 0)
        {
            MessageBox.Show(this, "Kaydedilecek çeviri geçmişi yok.", "Geçmiş", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dlg = new SaveFileDialog
        {
            Title = "Çeviri geçmişini kaydet",
            Filter = "Metin dosyası (*.txt)|*.txt",
            FileName = $"ceviri_gecmisi_{DateTime.Now:yyyyMMdd_HHmm}.txt"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            GecmisDeposu.TxtOlarakKaydet(dlg.FileName, _gecmis);
            Durum($"{_gecmis.Count} kayıt kaydedildi: {dlg.FileName}");
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Dosya kaydedilemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void GecmisiTemizle()
    {
        if (_gecmis.Count == 0) return;
        if (MessageBox.Show(this, "Tüm çeviri geçmişi silinsin mi?", "Geçmişi Temizle",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        _gecmis.Clear();
        GecmisiListele();
        GecmisiDiskeYaz();
        Durum("Çeviri geçmişi temizlendi.");
    }

    private void Durum(string mesaj) => lblDurum.Text = mesaj;
}
