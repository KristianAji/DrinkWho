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

    static string Kunci(ResepData r, int slot = -1)
    {
        if (slot < 1) slot = SaveSystem.SlotAktif;
        return $"{Awalan}s{slot}_{r.namaMinuman}";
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

        PlayerPrefs.SetInt(Kunci(r), bintang);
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
