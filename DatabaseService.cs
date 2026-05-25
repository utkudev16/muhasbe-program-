using System.IO;
using Microsoft.Data.Sqlite;

namespace EtaMuhasebeDemo;

public sealed class DatabaseService
{
    public string DatabasePath { get; }

    public DatabaseService(string databasePath)
    {
        DatabasePath = databasePath;
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        EnsureCreated();
    }

    public MuhasebeSistemi LoadOrCreate()
    {
        using var connection = Open();
        var hasData = ScalarLong(connection, "SELECT COUNT(*) FROM Hesaplar") > 0
            || ScalarLong(connection, "SELECT COUNT(*) FROM Cariler") > 0
            || ScalarLong(connection, "SELECT COUNT(*) FROM Stoklar") > 0;

        if (!hasData)
        {
            var seed = MuhasebeSistemi.OrnekSistemKur();
            Save(seed);
            return seed;
        }

        var sistem = MuhasebeSistemi.BosSistemKur();

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT HesapKodu,HesapAdi,HesapTipi,BorcToplami,AlacakToplami FROM Hesaplar ORDER BY HesapKodu";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                sistem.Hesaplar.Ekle(MuhasebeHesap.Restore(r.GetString(0), r.GetString(1), Enum.Parse<HesapTipi>(r.GetString(2)), r.GetDecimal(3), r.GetDecimal(4)));
            }
        }

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT CariKodu,Unvan,VergiDairesi,VergiNo,Adres,Il,Ilce,Telefon,Email,Yetkili,BorcToplami,AlacakToplami FROM Cariler ORDER BY CariKodu";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                sistem.Cariler.Ekle(CariKart.Restore(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5), r.GetString(6), r.GetString(7), r.GetString(8), r.GetString(9), r.GetDecimal(10), r.GetDecimal(11)));
            }
        }

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT StokKodu,BilesenAdi,Barkod,KdvOrani,Fiyat1,Miktar,Birim FROM Stoklar ORDER BY StokKodu";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                sistem.Stoklar.Ekle(StokKart.Restore(r.GetString(0), r.GetString(1), r.GetString(2), r.GetInt32(3), r.GetDecimal(4), r.GetDecimal(5), r.GetString(6)));
            }
        }

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT KasaKodu,KasaAdi,BorcToplami,AlacakToplami FROM Kasalar ORDER BY KasaKodu";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                sistem.Kasalar.Ekle(KasaKart.Restore(r.GetString(0), r.GetString(1), r.GetDecimal(2), r.GetDecimal(3)));
            }
        }

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT HesapKodu,HesapAdi,BankaKodu,IbanNo,BorcToplami,AlacakToplami FROM Bankalar ORDER BY HesapKodu";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                sistem.Bankalar.Ekle(BankaHesapKart.Restore(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetDecimal(4), r.GetDecimal(5)));
            }
        }

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT FaturaNo,FaturaTarihi,CariKodu,FaturaTipi FROM Faturalar ORDER BY FaturaTarihi,FaturaNo";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var fatura = new FaturaBaslik(r.GetString(0), DateTime.Parse(r.GetString(1)), r.GetString(2), Enum.Parse<FaturaTipi>(r.GetString(3)));
                LoadFaturaSatirlari(connection, fatura);
                sistem.Faturalar.Ekle(fatura);
            }
        }

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT FisNo,FisTarihi,FisTuru,KaynakBelgeNo FROM Fisler ORDER BY FisNo";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var fis = new MuhasebeFisi(r.GetInt32(0), DateTime.Parse(r.GetString(1)), r.GetString(2), r.GetString(3));
                LoadFisSatirlari(connection, fis);
                sistem.Fisler.Ekle(fis);
                sistem.SonFisNoAyarla(fis.FisNo);
            }
        }

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT Tarih,Arac,Kod,Aciklama,Tip,Tutar,FisNo FROM NakitHareketleri ORDER BY Tarih,FisNo";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                sistem.NakitHareketYukle(new NakitHareket(DateTime.Parse(r.GetString(0)), Enum.Parse<OdemeAraci>(r.GetString(1)), r.GetString(2), r.GetString(3), Enum.Parse<NakitHareketTipi>(r.GetString(4)), r.GetDecimal(5), r.GetInt32(6)));
            }
        }

        return sistem;
    }

    public void Save(MuhasebeSistemi sistem)
    {
        using var connection = Open();
        using var tx = connection.BeginTransaction();

        foreach (var table in new[] { "NakitHareketleri", "FisSatirlari", "Fisler", "FaturaSatirlari", "Faturalar", "Bankalar", "Kasalar", "Stoklar", "Cariler", "Hesaplar" })
        {
            Execute(connection, tx, $"DELETE FROM {table}");
        }

        foreach (var h in sistem.Hesaplar.Hepsi()) Execute(connection, tx, "INSERT INTO Hesaplar VALUES ($kod,$ad,$tip,$borc,$alacak)", ("$kod", h.HesapKodu), ("$ad", h.HesapAdi), ("$tip", h.HesapTipi.ToString()), ("$borc", h.BorcToplami), ("$alacak", h.AlacakToplami));
        foreach (var c in sistem.Cariler.Hepsi()) Execute(connection, tx, "INSERT INTO Cariler VALUES ($kod,$unvan,$vd,$vn,$adres,$il,$ilce,$tel,$email,$yetkili,$borc,$alacak)", ("$kod", c.CariKodu), ("$unvan", c.Unvan), ("$vd", c.VergiDairesi), ("$vn", c.VergiNo), ("$adres", c.Adres), ("$il", c.Il), ("$ilce", c.Ilce), ("$tel", c.Telefon), ("$email", c.Email), ("$yetkili", c.Yetkili), ("$borc", c.BorcToplami), ("$alacak", c.AlacakToplami));
        foreach (var s in sistem.Stoklar.Hepsi()) Execute(connection, tx, "INSERT INTO Stoklar VALUES ($kod,$ad,$barkod,$kdv,$fiyat,$miktar,$birim)", ("$kod", s.StokKodu), ("$ad", s.BilesenAdi), ("$barkod", s.Barkod), ("$kdv", s.KdvOrani), ("$fiyat", s.Fiyat1), ("$miktar", s.Miktar), ("$birim", s.Birim));
        foreach (var k in sistem.Kasalar.Hepsi()) Execute(connection, tx, "INSERT INTO Kasalar VALUES ($kod,$ad,$borc,$alacak)", ("$kod", k.KasaKodu), ("$ad", k.KasaAdi), ("$borc", k.BorcToplami), ("$alacak", k.AlacakToplami));
        foreach (var b in sistem.Bankalar.Hepsi()) Execute(connection, tx, "INSERT INTO Bankalar VALUES ($kod,$ad,$bankakodu,$iban,$borc,$alacak)", ("$kod", b.HesapKodu), ("$ad", b.HesapAdi), ("$bankakodu", b.BankaKodu), ("$iban", b.IbanNo), ("$borc", b.BorcToplami), ("$alacak", b.AlacakToplami));

        foreach (var f in sistem.Faturalar.Hepsi())
        {
            Execute(connection, tx, "INSERT INTO Faturalar VALUES ($no,$tarih,$cari,$tip,$brut,$kdv,$net)", ("$no", f.FaturaNo), ("$tarih", f.FaturaTarihi.ToString("O")), ("$cari", f.CariKodu), ("$tip", f.FaturaTipi.ToString()), ("$brut", f.BrutToplam), ("$kdv", f.KdvToplam), ("$net", f.NetToplam));
            foreach (var line in f.Satirlar) Execute(connection, tx, "INSERT INTO FaturaSatirlari VALUES ($id,$no,$stok,$miktar,$fiyat,$kdv,$matrah,$kdvtutar,$toplam)", ("$id", line.Id), ("$no", line.FaturaNo), ("$stok", line.StokKodu), ("$miktar", line.Miktar), ("$fiyat", line.BirimFiyat), ("$kdv", line.KdvOrani), ("$matrah", line.SatirMatrahi), ("$kdvtutar", line.KdvTutari), ("$toplam", line.SatirToplami));
        }

        foreach (var fis in sistem.Fisler.Hepsi())
        {
            Execute(connection, tx, "INSERT INTO Fisler VALUES ($no,$tarih,$tur,$kaynak,$borc,$alacak)", ("$no", fis.FisNo), ("$tarih", fis.FisTarihi.ToString("O")), ("$tur", fis.FisTuru), ("$kaynak", fis.KaynakBelgeNo), ("$borc", fis.ToplamBorc), ("$alacak", fis.ToplamAlacak));
            foreach (var line in fis.Satirlar) Execute(connection, tx, "INSERT INTO FisSatirlari VALUES ($id,$no,$hesap,$aciklama,$borc,$alacak)", ("$id", line.SatirId), ("$no", line.FisNo), ("$hesap", line.HesapKodu), ("$aciklama", line.Aciklama), ("$borc", line.Borc), ("$alacak", line.Alacak));
        }

        foreach (var n in sistem.NakitHareketleri) Execute(connection, tx, "INSERT INTO NakitHareketleri VALUES ($tarih,$arac,$kod,$aciklama,$tip,$tutar,$fis)", ("$tarih", n.Tarih.ToString("O")), ("$arac", n.Arac.ToString()), ("$kod", n.Kod), ("$aciklama", n.Aciklama), ("$tip", n.Tip.ToString()), ("$tutar", n.Tutar), ("$fis", n.FisNo));

        tx.Commit();
    }

    private void EnsureCreated()
    {
        using var connection = Open();
        var commands = new[]
        {
            "CREATE TABLE IF NOT EXISTS Hesaplar (HesapKodu TEXT PRIMARY KEY, HesapAdi TEXT NOT NULL, HesapTipi TEXT NOT NULL, BorcToplami NUMERIC NOT NULL, AlacakToplami NUMERIC NOT NULL)",
            "CREATE TABLE IF NOT EXISTS Cariler (CariKodu TEXT PRIMARY KEY, Unvan TEXT NOT NULL, VergiDairesi TEXT NOT NULL, VergiNo TEXT NOT NULL, Adres TEXT NOT NULL, Il TEXT NOT NULL, Ilce TEXT NOT NULL, Telefon TEXT NOT NULL, Email TEXT NOT NULL, Yetkili TEXT NOT NULL, BorcToplami NUMERIC NOT NULL, AlacakToplami NUMERIC NOT NULL)",
            "CREATE TABLE IF NOT EXISTS Stoklar (StokKodu TEXT PRIMARY KEY, BilesenAdi TEXT NOT NULL, Barkod TEXT NOT NULL, KdvOrani INTEGER NOT NULL, Fiyat1 NUMERIC NOT NULL, Miktar NUMERIC NOT NULL, Birim TEXT NOT NULL)",
            "CREATE TABLE IF NOT EXISTS Kasalar (KasaKodu TEXT PRIMARY KEY, KasaAdi TEXT NOT NULL, BorcToplami NUMERIC NOT NULL, AlacakToplami NUMERIC NOT NULL)",
            "CREATE TABLE IF NOT EXISTS Bankalar (HesapKodu TEXT PRIMARY KEY, HesapAdi TEXT NOT NULL, BankaKodu TEXT NOT NULL, IbanNo TEXT NOT NULL, BorcToplami NUMERIC NOT NULL, AlacakToplami NUMERIC NOT NULL)",
            "CREATE TABLE IF NOT EXISTS Faturalar (FaturaNo TEXT PRIMARY KEY, FaturaTarihi TEXT NOT NULL, CariKodu TEXT NOT NULL, FaturaTipi TEXT NOT NULL, BrutToplam NUMERIC NOT NULL, KdvToplam NUMERIC NOT NULL, NetToplam NUMERIC NOT NULL)",
            "CREATE TABLE IF NOT EXISTS FaturaSatirlari (Id INTEGER NOT NULL, FaturaNo TEXT NOT NULL, StokKodu TEXT NOT NULL, Miktar NUMERIC NOT NULL, BirimFiyat NUMERIC NOT NULL, KdvOrani INTEGER NOT NULL, SatirMatrahi NUMERIC NOT NULL, KdvTutari NUMERIC NOT NULL, SatirToplami NUMERIC NOT NULL, PRIMARY KEY (FaturaNo, Id))",
            "CREATE TABLE IF NOT EXISTS Fisler (FisNo INTEGER PRIMARY KEY, FisTarihi TEXT NOT NULL, FisTuru TEXT NOT NULL, KaynakBelgeNo TEXT NOT NULL, ToplamBorc NUMERIC NOT NULL, ToplamAlacak NUMERIC NOT NULL)",
            "CREATE TABLE IF NOT EXISTS FisSatirlari (SatirId INTEGER NOT NULL, FisNo INTEGER NOT NULL, HesapKodu TEXT NOT NULL, Aciklama TEXT NOT NULL, Borc NUMERIC NOT NULL, Alacak NUMERIC NOT NULL, PRIMARY KEY (FisNo, SatirId))",
            "CREATE TABLE IF NOT EXISTS NakitHareketleri (Tarih TEXT NOT NULL, Arac TEXT NOT NULL, Kod TEXT NOT NULL, Aciklama TEXT NOT NULL, Tip TEXT NOT NULL, Tutar NUMERIC NOT NULL, FisNo INTEGER NOT NULL)"
        };

        foreach (var command in commands) Execute(connection, null, command);
    }

    private static void LoadFaturaSatirlari(SqliteConnection connection, FaturaBaslik fatura)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id,StokKodu,Miktar,BirimFiyat,KdvOrani FROM FaturaSatirlari WHERE FaturaNo=$no ORDER BY Id";
        cmd.Parameters.AddWithValue("$no", fatura.FaturaNo);
        using var r = cmd.ExecuteReader();
        while (r.Read()) fatura.SatirEkle(new FaturaSatir(r.GetInt32(0), fatura.FaturaNo, r.GetString(1), r.GetDecimal(2), r.GetDecimal(3), r.GetInt32(4)));
    }

    private static void LoadFisSatirlari(SqliteConnection connection, MuhasebeFisi fis)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT HesapKodu,Aciklama,Borc,Alacak FROM FisSatirlari WHERE FisNo=$no ORDER BY SatirId";
        cmd.Parameters.AddWithValue("$no", fis.FisNo);
        using var r = cmd.ExecuteReader();
        while (r.Read()) fis.SatirEkle(r.GetString(0), r.GetString(1), r.GetDecimal(2), r.GetDecimal(3));
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection($"Data Source={DatabasePath}");
        connection.Open();
        return connection;
    }

    private static long ScalarLong(SqliteConnection connection, string sql)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        return (long)(cmd.ExecuteScalar() ?? 0L);
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction? tx, string sql, params (string Name, object? Value)[] parameters)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.Transaction = tx;
        foreach (var p in parameters) cmd.Parameters.AddWithValue(p.Name, p.Value ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }
}
