using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EtaMuhasebeDemo;

public partial class MainWindow
{
    private readonly DatabaseService _database;
    private readonly MuhasebeSistemi _sistem;
    private readonly List<InvoiceLineDraft> _invoiceLines = [];
    private readonly List<ManualVoucherLine> _manualLines = [];

    public MainWindow()
    {
        InitializeComponent();
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
        _database = new DatabaseService(Path.Combine(AppContext.BaseDirectory, "BanaaMuhasebe.db"));
        _sistem = _database.LoadOrCreate();

        FaturaTipBox.ItemsSource = Enum.GetValues<FaturaTipi>();
        FaturaTipBox.SelectedItem = FaturaTipi.Satis;
        FaturaTarihPicker.SelectedDate = DateTime.Today;
        NakitAracBox.ItemsSource = Enum.GetValues<OdemeAraci>();
        NakitAracBox.SelectedItem = OdemeAraci.Kasa;
        NakitTipBox.ItemsSource = Enum.GetValues<NakitHareketTipi>();
        NakitTipBox.SelectedItem = NakitHareketTipi.Giris;
        FisTarihPicker.SelectedDate = DateTime.Today;
        FaturaNoBox.Text = NextInvoiceNo();

        RefreshAll();
    }

    private void Dashboard_Click(object sender, RoutedEventArgs e) => Pages.SelectedIndex = 0;
    private void Cari_Click(object sender, RoutedEventArgs e) => Pages.SelectedIndex = 1;
    private void Stok_Click(object sender, RoutedEventArgs e) => Pages.SelectedIndex = 2;
    private void Fatura_Click(object sender, RoutedEventArgs e) => Pages.SelectedIndex = 3;
    private void KasaBanka_Click(object sender, RoutedEventArgs e) => Pages.SelectedIndex = 4;
    private void Muhasebe_Click(object sender, RoutedEventArgs e) => Pages.SelectedIndex = 5;
    private void Raporlar_Click(object sender, RoutedEventArgs e) => Pages.SelectedIndex = 6;

    private void CariKaydet_Click(object sender, RoutedEventArgs e) => TryRun(() =>
    {
        _sistem.Cariler.Ekle(new CariKart(
            CariKodBox.Text,
            CariUnvanBox.Text,
            CariVergiDairesiBox.Text,
            CariVergiNoBox.Text,
            CariAdresBox.Text,
            CariIlBox.Text,
            CariIlceBox.Text,
            CariTelefonBox.Text,
            CariEmailBox.Text,
            CariYetkiliBox.Text));

        Clear(CariKodBox, CariUnvanBox, CariVergiDairesiBox, CariVergiNoBox, CariAdresBox, CariIlBox, CariIlceBox, CariTelefonBox, CariEmailBox, CariYetkiliBox);
        SaveDatabase();
        RefreshAll();
    });

    private void StokKaydet_Click(object sender, RoutedEventArgs e) => TryRun(() =>
    {
        _sistem.Stoklar.Ekle(new StokKart(
            StokKodBox.Text,
            StokAdBox.Text,
            StokBarkodBox.Text,
            ParseInt(StokKdvBox.Text),
            ParseMoney(StokFiyatBox.Text),
            ParseMoney(StokMiktarBox.Text)));

        Clear(StokKodBox, StokAdBox, StokBarkodBox);
        StokKdvBox.Text = "20";
        StokFiyatBox.Text = "0";
        StokMiktarBox.Text = "0";
        SaveDatabase();
        RefreshAll();
    });

    private void FaturaTipBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (FaturaNoBox is not null) FaturaNoBox.Text = NextInvoiceNo();
    }

    private void FaturaStokBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SelectedCode(FaturaStokBox) is not { } code) return;
        var stock = _sistem.Stoklar.Getir(code);
        FaturaFiyatBox.Text = stock.Fiyat1.ToString("N2");
        FaturaKdvBox.Text = stock.KdvOrani.ToString();
        FaturaStokInfo.Text = $"Mevcut stok: {stock.Miktar:N2} {stock.Birim} | Stok degeri: {stock.StokDegeri:C}";
    }

    private void FaturaSatirEkle_Click(object sender, RoutedEventArgs e) => TryRun(() =>
    {
        var stockCode = SelectedCode(FaturaStokBox) ?? throw new InvalidOperationException("Stok seciniz.");
        var stock = _sistem.Stoklar.Getir(stockCode);
        var quantity = ParseMoney(FaturaMiktarBox.Text);
        var line = new InvoiceLineDraft(
            _invoiceLines.Count + 1,
            stockCode,
            stock.BilesenAdi,
            quantity,
            ParseMoney(FaturaFiyatBox.Text),
            ParseInt(FaturaKdvBox.Text));

        if ((FaturaTipi)FaturaTipBox.SelectedItem == FaturaTipi.Satis)
        {
            var alreadyInInvoice = _invoiceLines.Where(x => x.StokKodu == stockCode).Sum(x => x.Miktar);
            if (stock.Miktar < alreadyInInvoice + quantity)
            {
                throw new InvalidOperationException($"{stockCode} icin stok yetersiz. Mevcut: {stock.Miktar:N2}");
            }
        }

        _invoiceLines.Add(line);
        RefreshInvoiceLines();
    });

    private void FaturaSatirSil_Click(object sender, RoutedEventArgs e)
    {
        if (FaturaSatirGrid.SelectedItem is not InvoiceLineDraft selected) return;
        _invoiceLines.Remove(selected);
        ReindexInvoiceLines();
        RefreshInvoiceLines();
    }

    private void FaturaKaydet_Click(object sender, RoutedEventArgs e) => TryRun(() =>
    {
        var cariCode = SelectedCode(FaturaCariBox) ?? throw new InvalidOperationException("Cari seciniz.");
        var invoice = new FaturaBaslik(
            FaturaNoBox.Text,
            FaturaTarihPicker.SelectedDate ?? DateTime.Today,
            cariCode,
            (FaturaTipi)FaturaTipBox.SelectedItem);

        foreach (var line in _invoiceLines)
        {
            invoice.SatirEkle(new FaturaSatir(line.Id, invoice.FaturaNo, line.StokKodu, line.Miktar, line.BirimFiyat, line.KdvOrani));
        }

        var result = _sistem.FaturaKaydet(invoice);
        _invoiceLines.Clear();
        FaturaNoBox.Text = NextInvoiceNo();
        SaveDatabase();
        RefreshAll();
        MessageBox.Show($"Fatura kesildi.\nFis No: {result.MuhasebeFisi.FisNo}\nNet: {result.Fatura.NetToplam:C}", "Fatura", MessageBoxButton.OK, MessageBoxImage.Information);
    });

    private void KasaEkle_Click(object sender, RoutedEventArgs e) => TryRun(() =>
    {
        _sistem.Kasalar.Ekle(new KasaKart(KasaKodBox.Text, KasaAdBox.Text));
        Clear(KasaKodBox, KasaAdBox);
        SaveDatabase();
        RefreshAll();
    });

    private void BankaEkle_Click(object sender, RoutedEventArgs e) => TryRun(() =>
    {
        _sistem.Bankalar.Ekle(new BankaHesapKart(BankaKodBox.Text, BankaAdBox.Text, BankaKisaKodBox.Text, BankaIbanBox.Text));
        Clear(BankaKodBox, BankaAdBox, BankaKisaKodBox, BankaIbanBox);
        SaveDatabase();
        RefreshAll();
    });

    private void NakitAracBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshCashBankCodes();

    private void NakitKaydet_Click(object sender, RoutedEventArgs e) => TryRun(() =>
    {
        var code = SelectedCode(NakitKodBox) ?? throw new InvalidOperationException("Kasa/banka seciniz.");
        _sistem.NakitHareketKaydet(
            DateTime.Today,
            (OdemeAraci)NakitAracBox.SelectedItem,
            code,
            NakitAciklamaBox.Text,
            (NakitHareketTipi)NakitTipBox.SelectedItem,
            ParseMoney(NakitTutarBox.Text));

        NakitTutarBox.Text = "0";
        SaveDatabase();
        RefreshAll();
    });

    private void FisSatirEkle_Click(object sender, RoutedEventArgs e) => TryRun(() =>
    {
        var account = SelectedCode(FisHesapBox) ?? throw new InvalidOperationException("Hesap seciniz.");
        _manualLines.Add(new ManualVoucherLine(_manualLines.Count + 1, account, FisAciklamaBox.Text, ParseMoney(FisBorcBox.Text), ParseMoney(FisAlacakBox.Text)));
        FisBorcBox.Text = "0";
        FisAlacakBox.Text = "0";
        RefreshManualVoucher();
    });

    private void FisSatirSil_Click(object sender, RoutedEventArgs e)
    {
        if (ManuelFisGrid.SelectedItem is not ManualVoucherLine selected) return;
        _manualLines.Remove(selected);
        ReindexManualVoucher();
        RefreshManualVoucher();
    }

    private void FisKaydet_Click(object sender, RoutedEventArgs e) => TryRun(() =>
    {
        var fis = _sistem.ManuelFisKaydet(
            FisTarihPicker.SelectedDate ?? DateTime.Today,
            FisTurBox.Text,
            FisBelgeBox.Text,
            _manualLines.Select(x => new ManuelFisSatirTaslak(x.HesapKodu, x.Aciklama, x.Borc, x.Alacak)));

        _manualLines.Clear();
        FisBelgeBox.Text = $"MF-{fis.FisNo + 1:0000}";
        SaveDatabase();
        RefreshAll();
        MessageBox.Show($"Fis kaydedildi: {fis.FisNo}", "Muhasebe", MessageBoxButton.OK, MessageBoxImage.Information);
    });

    private void FisGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshSelectedVoucherLines();

    private void RefreshAll()
    {
        var totalStockValue = _sistem.Stoklar.Hepsi().Sum(x => x.StokDegeri);
        var salesTotal = _sistem.Faturalar.Hepsi().Where(x => x.FaturaTipi == FaturaTipi.Satis).Sum(x => x.NetToplam);
        var purchaseTotal = _sistem.Faturalar.Hepsi().Where(x => x.FaturaTipi == FaturaTipi.Alis).Sum(x => x.NetToplam);
        var cashTotal = _sistem.Kasalar.Hepsi().Sum(x => x.Bakiye) + _sistem.Bankalar.Hepsi().Sum(x => x.Bakiye);

        KpiCari.Text = _sistem.Cariler.Hepsi().Count().ToString();
        KpiCiro.Text = salesTotal.ToString("C");
        KpiTahsilat.Text = _sistem.Cariler.Hepsi().Sum(x => Math.Max(0, x.Bakiye)).ToString("C");
        KpiStokDegeri.Text = totalStockValue.ToString("C");

        CariToplamBorcText.Text = _sistem.Cariler.Hepsi().Sum(x => x.BorcToplami).ToString("C");
        CariToplamAlacakText.Text = _sistem.Cariler.Hepsi().Sum(x => x.AlacakToplami).ToString("C");
        CariNetBakiyeText.Text = _sistem.Cariler.Hepsi().Sum(x => x.Bakiye).ToString("C");
        StokAdetText.Text = _sistem.Stoklar.Hepsi().Count().ToString();
        StokMiktarText.Text = _sistem.Stoklar.Hepsi().Sum(x => x.Miktar).ToString("N2");
        StokDegerText.Text = totalStockValue.ToString("C");
        ReportStokDegeriText.Text = totalStockValue.ToString("C");
        ReportSatisText.Text = salesTotal.ToString("C");
        ReportAlisText.Text = purchaseTotal.ToString("C");
        ReportNakitText.Text = cashTotal.ToString("C");

        var cariRows = _sistem.Cariler.Hepsi().Select(x => new
        {
            x.CariKodu,
            x.Unvan,
            x.Yetkili,
            x.Telefon,
            x.Email,
            x.Il,
            x.Ilce,
            x.Adres,
            x.VergiDairesi,
            x.VergiNo,
            x.BorcToplami,
            x.AlacakToplami,
            x.Bakiye
        }).ToList();

        var stokRows = _sistem.Stoklar.Hepsi().Select(x => new
        {
            x.StokKodu,
            x.BilesenAdi,
            x.Barkod,
            x.KdvOrani,
            x.Fiyat1,
            x.Miktar,
            x.Birim,
            x.StokDegeri
        }).ToList();

        var salesRows = InvoiceRows(FaturaTipi.Satis);
        var purchaseRows = InvoiceRows(FaturaTipi.Alis);

        CariGrid.ItemsSource = cariRows;
        ReportCariGrid.ItemsSource = cariRows;
        StokGrid.ItemsSource = stokRows;
        ReportStokGrid.ItemsSource = stokRows;
        SatisFaturaGrid.ItemsSource = salesRows;
        AlisFaturaGrid.ItemsSource = purchaseRows;
        ReportSatisGrid.ItemsSource = salesRows;
        ReportAlisGrid.ItemsSource = purchaseRows;

        KasaGrid.ItemsSource = _sistem.Kasalar.Hepsi().Select(x => new { x.KasaKodu, x.KasaAdi, x.BorcToplami, x.AlacakToplami, x.Bakiye }).ToList();
        BankaGrid.ItemsSource = _sistem.Bankalar.Hepsi().Select(x => new { x.HesapKodu, x.HesapAdi, x.BankaKodu, x.IbanNo, x.BorcToplami, x.AlacakToplami, x.Bakiye }).ToList();
        NakitGrid.ItemsSource = _sistem.NakitHareketleri.Select(x => new { Tarih = x.Tarih.ToShortDateString(), x.Arac, x.Kod, x.Tip, x.Tutar, x.Aciklama, x.FisNo }).ToList();
        FisGrid.ItemsSource = _sistem.Fisler.Hepsi().OrderByDescending(x => x.FisNo).Select(x => new VoucherRow(x.FisNo, x.FisTarihi.ToShortDateString(), x.FisTuru, x.KaynakBelgeNo, x.ToplamBorc, x.ToplamAlacak, x.DengeleKontrol())).ToList();
        MizanGrid.ItemsSource = _sistem.Hesaplar.Hepsi().OrderBy(x => x.HesapKodu).Select(x => new { x.HesapKodu, x.HesapAdi, x.HesapTipi, x.BorcToplami, x.AlacakToplami, Bakiye = x.BakiyeVer() }).ToList();

        SetCombo(FaturaCariBox, _sistem.Cariler.Hepsi().Select(x => new ComboItem(x.CariKodu, $"{x.CariKodu} - {x.Unvan}")));
        SetCombo(FaturaStokBox, _sistem.Stoklar.Hepsi().Select(x => new ComboItem(x.StokKodu, $"{x.StokKodu} - {x.BilesenAdi}")));
        SetCombo(FisHesapBox, _sistem.Hesaplar.Hepsi().OrderBy(x => x.HesapKodu).Select(x => new ComboItem(x.HesapKodu, $"{x.HesapKodu} - {x.HesapAdi}")));

        RefreshCashBankCodes();
        RefreshInvoiceLines();
        RefreshManualVoucher();
        RefreshDashboardLists();
        RefreshSalesChart();
        RefreshSelectedVoucherLines();
    }

    private void SaveDatabase() => _database.Save(_sistem);

    private List<object> InvoiceRows(FaturaTipi type)
    {
        return _sistem.Faturalar.Hepsi()
            .Where(x => x.FaturaTipi == type)
            .OrderByDescending(x => x.FaturaTarihi)
            .Select(x => new
            {
                x.FaturaNo,
                Tarih = x.FaturaTarihi.ToShortDateString(),
                Cari = x.CariKodu,
                SatirSayisi = x.Satirlar.Count,
                x.BrutToplam,
                x.KdvToplam,
                x.NetToplam
            })
            .Cast<object>()
            .ToList();
    }

    private void RefreshDashboardLists()
    {
        RecentList.ItemsSource = _sistem.Faturalar.Hepsi()
            .OrderByDescending(x => x.FaturaTarihi)
            .Take(5)
            .Select(x => $"{x.FaturaTipi} faturasi {x.FaturaNo}   {x.NetToplam:C}")
            .ToList();

        LowStockList.ItemsSource = _sistem.Stoklar.Hepsi()
            .Where(x => x.Miktar <= 5)
            .Select(x => $"{x.BilesenAdi}     {x.Miktar:N0} {x.Birim}")
            .DefaultIfEmpty("Dusuk stok yok")
            .ToList();

        CariBalanceList.ItemsSource = _sistem.Cariler.Hepsi()
            .Select(x => $"{x.Unvan} | Borc: {x.BorcToplami:C} | Alacak: {x.AlacakToplami:C} | Bakiye: {x.Bakiye:C}")
            .ToList();

        BankBalanceList.ItemsSource = _sistem.Bankalar.Hepsi()
            .Select(x => $"{x.HesapAdi}     {x.Bakiye:C}")
            .ToList();
    }

    private void RefreshSalesChart()
    {
        SalesChartPanel.Children.Clear();
        var monthly = Enumerable.Range(1, 12)
            .Select(month => new
            {
                Month = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(month),
                Total = _sistem.Faturalar.Hepsi()
                    .Where(x => x.FaturaTipi == FaturaTipi.Satis && x.FaturaTarihi.Month == month)
                    .Sum(x => x.NetToplam)
            })
            .ToList();

        var max = Math.Max(1m, monthly.Max(x => x.Total));
        foreach (var item in monthly)
        {
            var column = new StackPanel { Width = 54, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(5, 0, 5, 0) };
            var amount = new TextBlock
            {
                Text = item.Total > 0 ? item.Total.ToString("N0") : "",
                Foreground = Brushes.White,
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var bar = new Border
            {
                Width = 28,
                Height = Math.Max(8, (double)(item.Total / max) * 230),
                Background = (Brush)FindResource("Accent"),
                CornerRadius = new CornerRadius(5),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var month = new TextBlock
            {
                Text = item.Month,
                Foreground = (Brush)FindResource("MutedText"),
                FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 0)
            };
            column.Children.Add(amount);
            column.Children.Add(bar);
            column.Children.Add(month);
            SalesChartPanel.Children.Add(column);
        }
    }

    private void RefreshInvoiceLines()
    {
        FaturaSatirGrid.ItemsSource = null;
        FaturaSatirGrid.ItemsSource = _invoiceLines;
        var gross = _invoiceLines.Sum(x => x.SatirMatrahi);
        var vat = _invoiceLines.Sum(x => x.KdvTutari);
        var net = _invoiceLines.Sum(x => x.SatirToplami);
        FaturaToplamText.Text = $"Mal Toplami\n{gross:C}\n\nKDV Toplami\n{vat:C}\n\nGenel Toplam\n{net:C}\n\nSatis faturasi stoktan duser.\nAlis faturasi stoga ekler.\nKayitla birlikte muhasebe fisi olusur.";
    }

    private void RefreshManualVoucher()
    {
        ManuelFisGrid.ItemsSource = null;
        ManuelFisGrid.ItemsSource = _manualLines;
        var debit = _manualLines.Sum(x => x.Borc);
        var credit = _manualLines.Sum(x => x.Alacak);
        var diff = debit - credit;
        FisDengeText.Text = $"Borc: {debit:N2}\nAlacak: {credit:N2}\nFark: {diff:N2}";
    }

    private void RefreshCashBankCodes()
    {
        if (NakitAracBox is null || NakitKodBox is null) return;
        var items = NakitAracBox.SelectedItem is OdemeAraci.Banka
            ? _sistem.Bankalar.Hepsi().Select(x => new ComboItem(x.HesapKodu, $"{x.HesapKodu} - {x.HesapAdi}"))
            : _sistem.Kasalar.Hepsi().Select(x => new ComboItem(x.KasaKodu, $"{x.KasaKodu} - {x.KasaAdi}"));
        SetCombo(NakitKodBox, items);
    }

    private void RefreshSelectedVoucherLines()
    {
        if (FisGrid.SelectedItem is not VoucherRow row)
        {
            FisSatirGrid.ItemsSource = null;
            return;
        }

        var fis = _sistem.Fisler.Getir(row.FisNo);
        FisSatirGrid.ItemsSource = fis.Satirlar.Select(x => new { x.SatirId, x.HesapKodu, x.Aciklama, x.Borc, x.Alacak }).ToList();
    }

    private string NextInvoiceNo()
    {
        var prefix = FaturaTipBox?.SelectedItem is FaturaTipi.Alis ? "AF" : "SF";
        return $"{prefix}-{DateTime.Today:yyyy}-{_sistem.Faturalar.Hepsi().Count() + 1:0000}";
    }

    private static void SetCombo(ComboBox combo, IEnumerable<ComboItem> items)
    {
        var current = SelectedCode(combo);
        var list = items.OrderBy(x => x.Code).ToList();
        combo.ItemsSource = list;
        combo.SelectedItem = current is null ? list.FirstOrDefault() : list.FirstOrDefault(x => x.Code == current) ?? list.FirstOrDefault();
    }

    private static string? SelectedCode(ComboBox combo) => combo.SelectedItem switch
    {
        ComboItem item => item.Code,
        string text when !string.IsNullOrWhiteSpace(text) => text,
        _ => null
    };

    private static decimal ParseMoney(string text)
    {
        text = text.Replace("TL", "", StringComparison.OrdinalIgnoreCase).Replace("₺", "").Trim();
        return decimal.Parse(text, NumberStyles.Number | NumberStyles.AllowCurrencySymbol, CultureInfo.CurrentCulture);
    }

    private static int ParseInt(string text) => int.Parse(text, NumberStyles.Integer, CultureInfo.CurrentCulture);

    private void ReindexInvoiceLines()
    {
        for (var i = 0; i < _invoiceLines.Count; i++) _invoiceLines[i] = _invoiceLines[i] with { Id = i + 1 };
    }

    private void ReindexManualVoucher()
    {
        for (var i = 0; i < _manualLines.Count; i++) _manualLines[i] = _manualLines[i] with { SatirNo = i + 1 };
    }

    private static void Clear(params TextBox[] boxes)
    {
        foreach (var box in boxes) box.Clear();
    }

    private static void TryRun(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Islem yapilamadi", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private sealed record ComboItem(string Code, string Text)
    {
        public override string ToString() => Text;
    }

    private sealed record InvoiceLineDraft(int Id, string StokKodu, string StokCinsi, decimal Miktar, decimal BirimFiyat, int KdvOrani)
    {
        public decimal SatirMatrahi => Math.Round(Miktar * BirimFiyat, 2, MidpointRounding.AwayFromZero);
        public decimal KdvTutari => Math.Round(SatirMatrahi * KdvOrani / 100m, 2, MidpointRounding.AwayFromZero);
        public decimal SatirToplami => SatirMatrahi + KdvTutari;
    }

    private sealed record ManualVoucherLine(int SatirNo, string HesapKodu, string Aciklama, decimal Borc, decimal Alacak);
    private sealed record VoucherRow(int FisNo, string Tarih, string FisTuru, string KaynakBelgeNo, decimal ToplamBorc, decimal ToplamAlacak, bool Dengeli);
}
