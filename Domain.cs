namespace EtaMuhasebeDemo;

public enum FaturaTipi { Alis = 1, Satis = 3 }
public enum HesapTipi { Aktif, Pasif, Gelir, Gider, Nazim }
public enum NakitHareketTipi { Giris, Cikis }
public enum OdemeAraci { Kasa, Banka }

public sealed class CariKart
{
    public CariKart(
        string cariKodu,
        string unvan,
        string vergiDairesi,
        string vergiNo,
        string adres = "",
        string il = "",
        string ilce = "",
        string telefon = "",
        string email = "",
        string yetkili = "")
    {
        CariKodu = Zorunlu(cariKodu, nameof(cariKodu));
        Unvan = Zorunlu(unvan, nameof(unvan));
        VergiDairesi = vergiDairesi.Trim();
        VergiNo = vergiNo.Trim();
        Adres = adres.Trim();
        Il = il.Trim();
        Ilce = ilce.Trim();
        Telefon = telefon.Trim();
        Email = email.Trim();
        Yetkili = yetkili.Trim();
    }

    public string CariKodu { get; }
    public string Unvan { get; private set; }
    public string VergiDairesi { get; private set; }
    public string VergiNo { get; private set; }
    public string Adres { get; private set; }
    public string Il { get; private set; }
    public string Ilce { get; private set; }
    public string Telefon { get; private set; }
    public string Email { get; private set; }
    public string Yetkili { get; private set; }
    public decimal BorcToplami { get; private set; }
    public decimal AlacakToplami { get; private set; }
    public decimal Bakiye => BorcToplami - AlacakToplami;

    public void Guncelle(string unvan, string vergiDairesi, string vergiNo, string adres, string il, string ilce, string telefon, string email, string yetkili)
    {
        Unvan = Zorunlu(unvan, nameof(unvan));
        VergiDairesi = vergiDairesi.Trim();
        VergiNo = vergiNo.Trim();
        Adres = adres.Trim();
        Il = il.Trim();
        Ilce = ilce.Trim();
        Telefon = telefon.Trim();
        Email = email.Trim();
        Yetkili = yetkili.Trim();
    }

    public void Borclandir(decimal tutar) => BorcToplami += PozitifTutar(tutar, nameof(tutar));
    public void Alacaklandir(decimal tutar) => AlacakToplami += PozitifTutar(tutar, nameof(tutar));
    public decimal BakiyeSorgula() => Bakiye;

    public static CariKart Restore(
        string cariKodu,
        string unvan,
        string vergiDairesi,
        string vergiNo,
        string adres,
        string il,
        string ilce,
        string telefon,
        string email,
        string yetkili,
        decimal borcToplami,
        decimal alacakToplami)
    {
        var cari = new CariKart(cariKodu, unvan, vergiDairesi, vergiNo, adres, il, ilce, telefon, email, yetkili);
        cari.BorcToplami = borcToplami;
        cari.AlacakToplami = alacakToplami;
        return cari;
    }

    private static string Zorunlu(string deger, string alan)
    {
        if (string.IsNullOrWhiteSpace(deger)) throw new ArgumentException("Zorunlu alan bos olamaz.", alan);
        return deger.Trim();
    }

    private static decimal PozitifTutar(decimal tutar, string alan)
    {
        if (tutar <= 0m) throw new ArgumentOutOfRangeException(alan, "Tutar pozitif olmalidir.");
        return tutar;
    }
}

public sealed class StokKart
{
    public StokKart(string stokKodu, string bilesenAdi, string barkod, int kdvOrani, decimal fiyat1, decimal miktar = 0m, string birim = "ADET")
    {
        StokKodu = Zorunlu(stokKodu, nameof(stokKodu));
        BilesenAdi = Zorunlu(bilesenAdi, nameof(bilesenAdi));
        Barkod = barkod.Trim();
        KdvOrani = kdvOrani is < 0 or > 100 ? throw new ArgumentOutOfRangeException(nameof(kdvOrani)) : kdvOrani;
        Fiyat1 = fiyat1 < 0m ? throw new ArgumentOutOfRangeException(nameof(fiyat1)) : fiyat1;
        Miktar = miktar < 0m ? throw new ArgumentOutOfRangeException(nameof(miktar)) : miktar;
        Birim = string.IsNullOrWhiteSpace(birim) ? "ADET" : birim.Trim();
    }

    public string StokKodu { get; }
    public string BilesenAdi { get; private set; }
    public string Barkod { get; private set; }
    public int KdvOrani { get; private set; }
    public decimal Fiyat1 { get; private set; }
    public decimal Miktar { get; private set; }
    public string Birim { get; private set; }
    public decimal StokDegeri => Math.Round(Miktar * Fiyat1, 2, MidpointRounding.AwayFromZero);

    public static StokKart Restore(string stokKodu, string bilesenAdi, string barkod, int kdvOrani, decimal fiyat1, decimal miktar, string birim)
    {
        return new StokKart(stokKodu, bilesenAdi, barkod, kdvOrani, fiyat1, miktar, birim);
    }

    public void StokGiris(decimal adet) => Miktar += PozitifMiktar(adet, nameof(adet));

    public void StokCikis(decimal adet)
    {
        adet = PozitifMiktar(adet, nameof(adet));
        if (Miktar < adet) throw new InvalidOperationException($"{StokKodu} icin yetersiz stok. Mevcut: {Miktar:N2}, istenen: {adet:N2}");
        Miktar -= adet;
    }

    private static string Zorunlu(string deger, string alan)
    {
        if (string.IsNullOrWhiteSpace(deger)) throw new ArgumentException("Zorunlu alan bos olamaz.", alan);
        return deger.Trim();
    }

    private static decimal PozitifMiktar(decimal miktar, string alan)
    {
        if (miktar <= 0m) throw new ArgumentOutOfRangeException(alan, "Miktar pozitif olmalidir.");
        return miktar;
    }
}

public sealed class FaturaBaslik
{
    private readonly List<FaturaSatir> _satirlar = [];

    public FaturaBaslik(string faturaNo, DateTime faturaTarihi, string cariKodu, FaturaTipi faturaTipi)
    {
        FaturaNo = Zorunlu(faturaNo, nameof(faturaNo));
        FaturaTarihi = faturaTarihi;
        CariKodu = Zorunlu(cariKodu, nameof(cariKodu));
        FaturaTipi = faturaTipi;
    }

    public string FaturaNo { get; }
    public DateTime FaturaTarihi { get; }
    public string CariKodu { get; }
    public FaturaTipi FaturaTipi { get; }
    public decimal BrutToplam => Satirlar.Sum(x => x.SatirMatrahi);
    public decimal KdvToplam => Satirlar.Sum(x => x.KdvTutari);
    public decimal NetToplam => Satirlar.Sum(x => x.SatirToplami);
    public IReadOnlyList<FaturaSatir> Satirlar => _satirlar;

    public void SatirEkle(FaturaSatir satir)
    {
        if (satir.FaturaNo != FaturaNo) throw new InvalidOperationException("Fatura satiri farkli bir faturaya ait.");
        if (_satirlar.Any(x => x.Id == satir.Id)) throw new InvalidOperationException($"Ayni satir id tekrar edemez: {satir.Id}");
        _satirlar.Add(satir);
    }

    public void FaturaKaydet()
    {
        if (_satirlar.Count == 0) throw new InvalidOperationException("Fatura en az bir satir icermelidir.");
    }

    private static string Zorunlu(string deger, string alan)
    {
        if (string.IsNullOrWhiteSpace(deger)) throw new ArgumentException("Zorunlu alan bos olamaz.", alan);
        return deger.Trim();
    }
}

public sealed class FaturaSatir
{
    public FaturaSatir(int id, string faturaNo, string stokKodu, decimal miktar, decimal birimFiyat, int kdvOrani)
    {
        if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
        Id = id;
        FaturaNo = Zorunlu(faturaNo, nameof(faturaNo));
        StokKodu = Zorunlu(stokKodu, nameof(stokKodu));
        Miktar = miktar > 0m ? miktar : throw new ArgumentOutOfRangeException(nameof(miktar));
        BirimFiyat = birimFiyat >= 0m ? birimFiyat : throw new ArgumentOutOfRangeException(nameof(birimFiyat));
        KdvOrani = kdvOrani is >= 0 and <= 100 ? kdvOrani : throw new ArgumentOutOfRangeException(nameof(kdvOrani));
    }

    public int Id { get; }
    public string FaturaNo { get; }
    public string StokKodu { get; }
    public decimal Miktar { get; }
    public decimal BirimFiyat { get; }
    public int KdvOrani { get; }
    public decimal SatirMatrahi => ParaYuvarla(Miktar * BirimFiyat);
    public decimal KdvTutari => ParaYuvarla(SatirMatrahi * KdvOrani / 100m);
    public decimal SatirToplami => SatirMatrahi + KdvTutari;

    private static decimal ParaYuvarla(decimal tutar) => Math.Round(tutar, 2, MidpointRounding.AwayFromZero);

    private static string Zorunlu(string deger, string alan)
    {
        if (string.IsNullOrWhiteSpace(deger)) throw new ArgumentException("Zorunlu alan bos olamaz.", alan);
        return deger.Trim();
    }
}

public sealed class MuhasebeHesap
{
    public MuhasebeHesap(string hesapKodu, string hesapAdi, HesapTipi hesapTipi)
    {
        HesapKodu = Zorunlu(hesapKodu, nameof(hesapKodu));
        HesapAdi = Zorunlu(hesapAdi, nameof(hesapAdi));
        HesapTipi = hesapTipi;
    }

    public string HesapKodu { get; }
    public string HesapAdi { get; }
    public HesapTipi HesapTipi { get; }
    public decimal BorcToplami { get; private set; }
    public decimal AlacakToplami { get; private set; }

    public void BorcYaz(decimal tutar) => BorcToplami += PozitifTutar(tutar, nameof(tutar));
    public void AlacakYaz(decimal tutar) => AlacakToplami += PozitifTutar(tutar, nameof(tutar));

    public decimal BakiyeVer() => HesapTipi is HesapTipi.Pasif or HesapTipi.Gelir
        ? AlacakToplami - BorcToplami
        : BorcToplami - AlacakToplami;

    public static MuhasebeHesap Restore(string hesapKodu, string hesapAdi, HesapTipi hesapTipi, decimal borcToplami, decimal alacakToplami)
    {
        var hesap = new MuhasebeHesap(hesapKodu, hesapAdi, hesapTipi);
        hesap.BorcToplami = borcToplami;
        hesap.AlacakToplami = alacakToplami;
        return hesap;
    }

    private static string Zorunlu(string deger, string alan)
    {
        if (string.IsNullOrWhiteSpace(deger)) throw new ArgumentException("Zorunlu alan bos olamaz.", alan);
        return deger.Trim();
    }

    private static decimal PozitifTutar(decimal tutar, string alan)
    {
        if (tutar <= 0m) throw new ArgumentOutOfRangeException(alan, "Tutar pozitif olmalidir.");
        return tutar;
    }
}

public sealed class MuhasebeFisi
{
    private readonly List<MuhasebeFisSatir> _satirlar = [];

    public MuhasebeFisi(int fisNo, DateTime fisTarihi, string fisTuru, string kaynakBelgeNo)
    {
        if (fisNo <= 0) throw new ArgumentOutOfRangeException(nameof(fisNo));
        FisNo = fisNo;
        FisTarihi = fisTarihi;
        FisTuru = Zorunlu(fisTuru, nameof(fisTuru));
        KaynakBelgeNo = Zorunlu(kaynakBelgeNo, nameof(kaynakBelgeNo));
    }

    public int FisNo { get; }
    public DateTime FisTarihi { get; }
    public string FisTuru { get; }
    public string KaynakBelgeNo { get; }
    public IReadOnlyList<MuhasebeFisSatir> Satirlar => _satirlar;
    public decimal ToplamBorc => _satirlar.Sum(x => x.Borc);
    public decimal ToplamAlacak => _satirlar.Sum(x => x.Alacak);

    public void SatirEkle(string hesapKodu, string aciklama, decimal borc, decimal alacak)
    {
        if (borc < 0m || alacak < 0m) throw new ArgumentOutOfRangeException(nameof(borc), "Borc/alacak negatif olamaz.");
        if ((borc == 0m && alacak == 0m) || (borc > 0m && alacak > 0m)) throw new InvalidOperationException("Bir fis satirinda sadece borc veya sadece alacak olmalidir.");
        _satirlar.Add(new MuhasebeFisSatir(_satirlar.Count + 1, FisNo, hesapKodu, aciklama, borc, alacak));
    }

    public void FisKaydet()
    {
        if (_satirlar.Count < 2) throw new InvalidOperationException("Muhasebe fisi en az iki satir icermelidir.");
        if (!DengeleKontrol()) throw new InvalidOperationException($"Fis dengeli degil. Borc: {ToplamBorc:N2}, Alacak: {ToplamAlacak:N2}");
    }

    public bool DengeleKontrol() => ToplamBorc == ToplamAlacak;

    private static string Zorunlu(string deger, string alan)
    {
        if (string.IsNullOrWhiteSpace(deger)) throw new ArgumentException("Zorunlu alan bos olamaz.", alan);
        return deger.Trim();
    }
}

public sealed record MuhasebeFisSatir(int SatirId, int FisNo, string HesapKodu, string Aciklama, decimal Borc, decimal Alacak);

public sealed class KasaKart
{
    public KasaKart(string kasaKodu, string kasaAdi)
    {
        KasaKodu = Zorunlu(kasaKodu, nameof(kasaKodu));
        KasaAdi = Zorunlu(kasaAdi, nameof(kasaAdi));
    }

    public string KasaKodu { get; }
    public string KasaAdi { get; }
    public decimal BorcToplami { get; private set; }
    public decimal AlacakToplami { get; private set; }
    public decimal Bakiye => BorcToplami - AlacakToplami;

    public static KasaKart Restore(string kasaKodu, string kasaAdi, decimal borcToplami, decimal alacakToplami)
    {
        var kasa = new KasaKart(kasaKodu, kasaAdi);
        kasa.BorcToplami = borcToplami;
        kasa.AlacakToplami = alacakToplami;
        return kasa;
    }

    public void HareketIsle(NakitHareketTipi tip, decimal tutar)
    {
        if (tutar <= 0m) throw new ArgumentOutOfRangeException(nameof(tutar));
        if (tip == NakitHareketTipi.Giris) BorcToplami += tutar; else AlacakToplami += tutar;
    }

    private static string Zorunlu(string deger, string alan)
    {
        if (string.IsNullOrWhiteSpace(deger)) throw new ArgumentException("Zorunlu alan bos olamaz.", alan);
        return deger.Trim();
    }
}

public sealed class BankaHesapKart
{
    public BankaHesapKart(string hesapKodu, string hesapAdi, string bankaKodu, string ibanNo)
    {
        HesapKodu = Zorunlu(hesapKodu, nameof(hesapKodu));
        HesapAdi = Zorunlu(hesapAdi, nameof(hesapAdi));
        BankaKodu = bankaKodu.Trim();
        IbanNo = ibanNo.Trim();
    }

    public string HesapKodu { get; }
    public string HesapAdi { get; }
    public string BankaKodu { get; }
    public string IbanNo { get; }
    public decimal BorcToplami { get; private set; }
    public decimal AlacakToplami { get; private set; }
    public decimal Bakiye => BorcToplami - AlacakToplami;

    public static BankaHesapKart Restore(string hesapKodu, string hesapAdi, string bankaKodu, string ibanNo, decimal borcToplami, decimal alacakToplami)
    {
        var banka = new BankaHesapKart(hesapKodu, hesapAdi, bankaKodu, ibanNo);
        banka.BorcToplami = borcToplami;
        banka.AlacakToplami = alacakToplami;
        return banka;
    }

    public void HareketIsle(NakitHareketTipi tip, decimal tutar)
    {
        if (tutar <= 0m) throw new ArgumentOutOfRangeException(nameof(tutar));
        if (tip == NakitHareketTipi.Giris) BorcToplami += tutar; else AlacakToplami += tutar;
    }

    private static string Zorunlu(string deger, string alan)
    {
        if (string.IsNullOrWhiteSpace(deger)) throw new ArgumentException("Zorunlu alan bos olamaz.", alan);
        return deger.Trim();
    }
}

public sealed record FaturaKayitSonucu(FaturaBaslik Fatura, MuhasebeFisi MuhasebeFisi);
public sealed record NakitHareket(DateTime Tarih, OdemeAraci Arac, string Kod, string Aciklama, NakitHareketTipi Tip, decimal Tutar, int FisNo);
public sealed record ManuelFisSatirTaslak(string HesapKodu, string Aciklama, decimal Borc, decimal Alacak);

public sealed class MuhasebeSistemi
{
    private int _sonFisNo;
    private readonly List<NakitHareket> _nakitHareketleri = [];

    private MuhasebeSistemi() { }

    public CariRepository Cariler { get; } = new();
    public StokRepository Stoklar { get; } = new();
    public HesapRepository Hesaplar { get; } = new();
    public KasaRepository Kasalar { get; } = new();
    public BankaRepository Bankalar { get; } = new();
    public FaturaRepository Faturalar { get; } = new();
    public MuhasebeFisRepository Fisler { get; } = new();
    public IReadOnlyList<NakitHareket> NakitHareketleri => _nakitHareketleri;

    public static MuhasebeSistemi BosSistemKur() => new();

    public static MuhasebeSistemi OrnekSistemKur()
    {
        var sistem = new MuhasebeSistemi();
        sistem.Hesaplar.Ekle(new MuhasebeHesap("100", "Kasa", HesapTipi.Aktif));
        sistem.Hesaplar.Ekle(new MuhasebeHesap("102", "Bankalar", HesapTipi.Aktif));
        sistem.Hesaplar.Ekle(new MuhasebeHesap("120", "Alicilar", HesapTipi.Aktif));
        sistem.Hesaplar.Ekle(new MuhasebeHesap("153", "Ticari Mallar", HesapTipi.Aktif));
        sistem.Hesaplar.Ekle(new MuhasebeHesap("191", "Indirilecek KDV", HesapTipi.Aktif));
        sistem.Hesaplar.Ekle(new MuhasebeHesap("320", "Saticilar", HesapTipi.Pasif));
        sistem.Hesaplar.Ekle(new MuhasebeHesap("391", "Hesaplanan KDV", HesapTipi.Pasif));
        sistem.Hesaplar.Ekle(new MuhasebeHesap("600", "Yurt Ici Satislar", HesapTipi.Gelir));

        sistem.Kasalar.Ekle(new KasaKart("KASA.001", "Merkez TL Kasa"));
        sistem.Bankalar.Ekle(new BankaHesapKart("BANKA.001", "Is Bankasi TL Hesabi", "ISB", "TR000000000000000000000000"));
        sistem.Cariler.Ekle(new CariKart("CARI.001", "NESE TEDARIK LTD. STI.", "KADIKOY", "1234567890"));
        sistem.Stoklar.Ekle(new StokKart("STK.001", "Muhasebe Programi Kurulum Hizmeti", "869000000001", 20, 10000m, 10m));
        return sistem;
    }

    public void SonFisNoAyarla(int sonFisNo) => _sonFisNo = Math.Max(_sonFisNo, sonFisNo);
    public void NakitHareketYukle(NakitHareket hareket) => _nakitHareketleri.Add(hareket);

    public FaturaKayitSonucu FaturaKaydet(FaturaBaslik fatura)
    {
        fatura.FaturaKaydet();
        Cariler.Getir(fatura.CariKodu);
        foreach (var satir in fatura.Satirlar) Stoklar.Getir(satir.StokKodu);
        StokMiktarlariniDogrula(fatura);

        var fis = EntegrasyonFisiOlustur(fatura);
        fis.FisKaydet();

        Faturalar.Ekle(fatura);
        Fisler.Ekle(fis);
        StokHareketleriniIsle(fatura);
        CariHareketiniIsle(fatura);
        HesapHareketleriniIsle(fis);
        return new FaturaKayitSonucu(fatura, fis);
    }

    public MuhasebeFisi ManuelFisKaydet(DateTime tarih, string fisTuru, string kaynakBelgeNo, IEnumerable<ManuelFisSatirTaslak> satirlar)
    {
        var fis = new MuhasebeFisi(++_sonFisNo, tarih, fisTuru, kaynakBelgeNo);

        foreach (var satir in satirlar)
        {
            Hesaplar.Getir(satir.HesapKodu);
            fis.SatirEkle(satir.HesapKodu, satir.Aciklama, satir.Borc, satir.Alacak);
        }

        fis.FisKaydet();
        Fisler.Ekle(fis);
        HesapHareketleriniIsle(fis);
        return fis;
    }

    public NakitHareket NakitHareketKaydet(DateTime tarih, OdemeAraci arac, string kod, string aciklama, NakitHareketTipi tip, decimal tutar)
    {
        if (tutar <= 0m) throw new ArgumentOutOfRangeException(nameof(tutar));

        var fis = new MuhasebeFisi(++_sonFisNo, tarih, arac == OdemeAraci.Kasa ? "KASA" : "BANKA", kod);
        var nakitHesap = arac == OdemeAraci.Kasa ? "100" : "102";
        var karsiHesap = tip == NakitHareketTipi.Giris ? "120" : "320";

        if (tip == NakitHareketTipi.Giris)
        {
            fis.SatirEkle(nakitHesap, aciklama, tutar, 0m);
            fis.SatirEkle(karsiHesap, aciklama, 0m, tutar);
        }
        else
        {
            fis.SatirEkle(karsiHesap, aciklama, tutar, 0m);
            fis.SatirEkle(nakitHesap, aciklama, 0m, tutar);
        }

        fis.FisKaydet();
        Fisler.Ekle(fis);
        HesapHareketleriniIsle(fis);

        if (arac == OdemeAraci.Kasa) Kasalar.Getir(kod).HareketIsle(tip, tutar);
        else Bankalar.Getir(kod).HareketIsle(tip, tutar);

        var hareket = new NakitHareket(tarih, arac, kod, aciklama, tip, tutar, fis.FisNo);
        _nakitHareketleri.Add(hareket);
        return hareket;
    }

    private MuhasebeFisi EntegrasyonFisiOlustur(FaturaBaslik fatura)
    {
        var fis = new MuhasebeFisi(++_sonFisNo, fatura.FaturaTarihi, "ENTEGRASYON", fatura.FaturaNo);
        if (fatura.FaturaTipi == FaturaTipi.Satis)
        {
            fis.SatirEkle("120", $"{fatura.FaturaNo} satis faturasi", fatura.NetToplam, 0m);
            fis.SatirEkle("600", $"{fatura.FaturaNo} mal/hizmet satisi", 0m, fatura.BrutToplam);
            if (fatura.KdvToplam > 0m) fis.SatirEkle("391", $"{fatura.FaturaNo} hesaplanan KDV", 0m, fatura.KdvToplam);
        }
        else
        {
            fis.SatirEkle("153", $"{fatura.FaturaNo} mal alisi", fatura.BrutToplam, 0m);
            if (fatura.KdvToplam > 0m) fis.SatirEkle("191", $"{fatura.FaturaNo} indirilecek KDV", fatura.KdvToplam, 0m);
            fis.SatirEkle("320", $"{fatura.FaturaNo} alis faturasi", 0m, fatura.NetToplam);
        }

        return fis;
    }

    private void StokHareketleriniIsle(FaturaBaslik fatura)
    {
        foreach (var satir in fatura.Satirlar)
        {
            var stok = Stoklar.Getir(satir.StokKodu);
            if (fatura.FaturaTipi == FaturaTipi.Alis) stok.StokGiris(satir.Miktar);
            else stok.StokCikis(satir.Miktar);
        }
    }

    private void StokMiktarlariniDogrula(FaturaBaslik fatura)
    {
        if (fatura.FaturaTipi != FaturaTipi.Satis)
        {
            return;
        }

        foreach (var grup in fatura.Satirlar.GroupBy(x => x.StokKodu))
        {
            var stok = Stoklar.Getir(grup.Key);
            var istenen = grup.Sum(x => x.Miktar);

            if (stok.Miktar < istenen)
            {
                throw new InvalidOperationException($"{stok.StokKodu} icin yetersiz stok. Mevcut: {stok.Miktar:N2}, istenen: {istenen:N2}");
            }
        }
    }

    private void CariHareketiniIsle(FaturaBaslik fatura)
    {
        var cari = Cariler.Getir(fatura.CariKodu);
        if (fatura.FaturaTipi == FaturaTipi.Satis) cari.Borclandir(fatura.NetToplam);
        else cari.Alacaklandir(fatura.NetToplam);
    }

    private void HesapHareketleriniIsle(MuhasebeFisi fis)
    {
        foreach (var satir in fis.Satirlar)
        {
            var hesap = Hesaplar.Getir(satir.HesapKodu);
            if (satir.Borc > 0m) hesap.BorcYaz(satir.Borc); else hesap.AlacakYaz(satir.Alacak);
        }
    }
}

public sealed class CariRepository : RepositoryBase<string, CariKart>
{
    public CariKart Ekle(CariKart cari) => Add(cari.CariKodu, cari, $"Cari zaten var: {cari.CariKodu}");
    public CariKart Getir(string kod) => Get(kod, $"Cari bulunamadi: {kod}");
}

public sealed class StokRepository : RepositoryBase<string, StokKart>
{
    public StokKart Ekle(StokKart stok) => Add(stok.StokKodu, stok, $"Stok zaten var: {stok.StokKodu}");
    public StokKart Getir(string kod) => Get(kod, $"Stok bulunamadi: {kod}");
}

public sealed class HesapRepository : RepositoryBase<string, MuhasebeHesap>
{
    public MuhasebeHesap Ekle(MuhasebeHesap hesap) => Add(hesap.HesapKodu, hesap, $"Hesap zaten var: {hesap.HesapKodu}");
    public MuhasebeHesap Getir(string kod) => Get(kod, $"Hesap bulunamadi: {kod}");
}

public sealed class KasaRepository : RepositoryBase<string, KasaKart>
{
    public KasaKart Ekle(KasaKart kasa) => Add(kasa.KasaKodu, kasa, $"Kasa zaten var: {kasa.KasaKodu}");
    public KasaKart Getir(string kod) => Get(kod, $"Kasa bulunamadi: {kod}");
}

public sealed class BankaRepository : RepositoryBase<string, BankaHesapKart>
{
    public BankaHesapKart Ekle(BankaHesapKart banka) => Add(banka.HesapKodu, banka, $"Banka hesabi zaten var: {banka.HesapKodu}");
    public BankaHesapKart Getir(string kod) => Get(kod, $"Banka hesabi bulunamadi: {kod}");
}

public sealed class FaturaRepository : RepositoryBase<string, FaturaBaslik>
{
    public FaturaBaslik Ekle(FaturaBaslik fatura) => Add(fatura.FaturaNo, fatura, $"Fatura zaten var: {fatura.FaturaNo}");
    public FaturaBaslik Getir(string no) => Get(no, $"Fatura bulunamadi: {no}");
}

public sealed class MuhasebeFisRepository : RepositoryBase<int, MuhasebeFisi>
{
    public MuhasebeFisi Ekle(MuhasebeFisi fis) => Add(fis.FisNo, fis, $"Fis zaten var: {fis.FisNo}");
    public MuhasebeFisi Getir(int no) => Get(no, $"Fis bulunamadi: {no}");
}

public abstract class RepositoryBase<TKey, TValue> where TKey : notnull
{
    private readonly Dictionary<TKey, TValue> _items = new();

    protected TValue Add(TKey key, TValue value, string duplicateMessage)
    {
        if (!_items.TryAdd(key, value)) throw new InvalidOperationException(duplicateMessage);
        return value;
    }

    protected TValue Get(TKey key, string notFoundMessage) => _items.TryGetValue(key, out var item) ? item : throw new KeyNotFoundException(notFoundMessage);
    public IEnumerable<TValue> Hepsi() => _items.Values;
}
