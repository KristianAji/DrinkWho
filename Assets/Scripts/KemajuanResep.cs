using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Menyimpan kemajuan pemain untuk Buku Resep per-slot (tersimpan di PlayerPrefs).
/// Resep dianggap "terbuka" setelah pernah disajikan dengan grade A, B, atau C.
/// Bintang = grade terbaik yang pernah diraih: A = 5, B = 4, C = 3.
/// </summary>
public static class KemajuanResep
{
    const string Awalan = "DW_resep_";
    const string AwalanDaftarKunci = "DW_resep_daftar_s";

    static string Kunci(ResepData r, int slot = -1)
    {
        if (slot < 1) slot = SaveSystem.SlotAktif;
        return $"{Awalan}s{slot}_{r.namaMinuman}";
    }

    static void DaftarkanKunciResep(string namaMinuman, int slot)
    {
        if (string.IsNullOrEmpty(namaMinuman)) return;
        string keyDaftar = AwalanDaftarKunci + slot;
        string isi = PlayerPrefs.GetString(keyDaftar, "");
        var daftar = new HashSet<string>(isi.Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries));
        if (daftar.Add(namaMinuman))
        {
            PlayerPrefs.SetString(keyDaftar, string.Join("|", daftar));
        }
    }

    public static int BintangDariGrade(char grade)
    {
        switch (char.ToUpper(grade))
        {
            case 'A': return 5;
            case 'B': return 4;
            case 'C': return 3;
            case 'D': return 2;
            case 'E': return 1;
            default: return 0;
        }
    }

    public static int Bintang(ResepData r, int slot = -1)
    {
        if (r == null) return 0;
        if (slot < 1) slot = SaveSystem.SlotAktif;

        string keyBaru = Kunci(r, slot);
        if (PlayerPrefs.HasKey(keyBaru))
            return PlayerPrefs.GetInt(keyBaru, 0);

        // Fallback untuk slot 1 jika masih memakai data lama sebelum multi-slot
        if (slot == 1 && PlayerPrefs.HasKey(Awalan + r.namaMinuman))
        {
            int nilaiLama = PlayerPrefs.GetInt(Awalan + r.namaMinuman, 0);
            PlayerPrefs.SetInt(keyBaru, nilaiLama);
            DaftarkanKunciResep(r.namaMinuman, slot);
            return nilaiLama;
        }

        return 0;
    }

    public static bool Terbuka(ResepData r, int slot = -1)
    {
        return Bintang(r, slot) > 0;
    }

    // Dipanggil GameManager setiap kali pesanan disajikan
    public static void Catat(ResepData r, char grade)
    {
        if (r == null) return;

        int bintang = BintangDariGrade(grade);
        if (bintang <= Bintang(r)) return;

        int slot = SaveSystem.SlotAktif;
        PlayerPrefs.SetInt(Kunci(r, slot), bintang);
        DaftarkanKunciResep(r.namaMinuman, slot);
        PlayerPrefs.Save();
    }

    public static void Hapus(ResepData r, int slot = -1)
    {
        if (r != null) PlayerPrefs.DeleteKey(Kunci(r, slot));
    }

    /// <summary>
    /// Menghapus seluruh progres resep untuk slot tertentu (dipanggil saat slot direset/dihapus).
    /// </summary>
    public static void HapusSemuaResepSlot(int slot)
    {
        // 1. Hapus berdasarkan daftar nama resep yang tercatat di PlayerPrefs
        //    (tetap bekerja meski aset ResepData belum dimuat di scene MainMenu)
        string keyDaftar = AwalanDaftarKunci + slot;
        string isi = PlayerPrefs.GetString(keyDaftar, "");
        if (!string.IsNullOrEmpty(isi))
        {
            foreach (var nama in isi.Split(new[] { '|' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                PlayerPrefs.DeleteKey($"{Awalan}s{slot}_{nama}");
                if (slot == 1)
                    PlayerPrefs.DeleteKey(Awalan + nama);
            }
        }
        PlayerPrefs.DeleteKey(keyDaftar);

        // 2. Sapu bersih juga dari ResepData yang sedang termuat di memori
        var semua = Resources.FindObjectsOfTypeAll<ResepData>();
        if (semua != null)
        {
            foreach (var r in semua)
            {
                if (r != null)
                {
                    PlayerPrefs.DeleteKey(Kunci(r, slot));
                    if (slot == 1)
                        PlayerPrefs.DeleteKey(Awalan + r.namaMinuman);
                }
            }
        }
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Menghitung jumlah resep yang sudah terbuka di slot tertentu.
    /// </summary>
    public static int HitungResepTerbuka(List<ResepData> daftar, int slot = -1)
    {
        if (daftar == null) return 0;
        int count = 0;
        foreach (var r in daftar)
        {
            if (r != null && Terbuka(r, slot)) count++;
        }
        return count;
    }
}
