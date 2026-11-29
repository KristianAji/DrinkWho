using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Mengelola status bahan yang sudah terbuka/dibeli dan memfilter resep yang tersedia.
/// Pasang komponen ini pada GameObject "GameManager" di scene Kasir.
/// </summary>
public class BahanManager : MonoBehaviour
{
    public static BahanManager Instance { get; private set; }

    [Header("Daftar Semua Bahan (20 Bahan)")]
    public List<BahanData> semuaBahan = new List<BahanData>();

    private readonly HashSet<string> bahanTerbuka = new HashSet<string>();

    // Dipanggil setiap kali ada bahan baru yang terbuka atau data dimuat
    public event Action OnBahanBerubah;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        PastikanDaftarBahanTerisi();
        ResetKeAwal();
    }

#if UNITY_EDITOR
    // Mengisi daftar semuaBahan otomatis saat komponen pertama kali dipasang di Inspector
    void Reset()
    {
        MuatSemuaBahanDiEditor();
    }

    void MuatSemuaBahanDiEditor()
    {
        semuaBahan.Clear();
        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:BahanData", new[] { "Assets/Data/Bahan" });
        foreach (string guid in guids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            var bahan = UnityEditor.AssetDatabase.LoadAssetAtPath<BahanData>(path);
            if (bahan != null && !semuaBahan.Contains(bahan))
                semuaBahan.Add(bahan);
        }

        semuaBahan = semuaBahan
            .OrderBy(b => b.levelMinimum)
            .ThenBy(b => b.hargaBeli)
            .ThenBy(b => b.id)
            .ToList();
    }
#endif

    void PastikanDaftarBahanTerisi()
    {
        if (semuaBahan.Count > 0) return;

#if UNITY_EDITOR
        MuatSemuaBahanDiEditor();
        if (semuaBahan.Count > 0) return;
#endif

        // Fallback saat runtime build jika Inspector lupa diisi: ambil dari daftar resep
        if (GameManager.Instance != null && GameManager.Instance.semuaResep != null)
        {
            foreach (var resep in GameManager.Instance.semuaResep)
            {
                if (resep == null || resep.bahanWajib == null) continue;
                foreach (var b in resep.bahanWajib)
                {
                    if (b != null && !semuaBahan.Contains(b))
                        semuaBahan.Add(b);
                }
            }
        }
    }

    /// <summary>
    /// Mengembalikan daftar bahan ke kondisi awal (hanya Tier 0 / tersediaDiAwal).
    /// </summary>
    public void ResetKeAwal()
    {
        PastikanDaftarBahanTerisi();
        bahanTerbuka.Clear();

        foreach (var b in semuaBahan)
        {
            if (b != null && b.tersediaDiAwal && !string.IsNullOrEmpty(b.id))
                bahanTerbuka.Add(b.id);
        }

        OnBahanBerubah?.Invoke();
    }

    /// <summary>
    /// Memuat daftar ID bahan dari SaveSystem (tetap memastikan Tier 0 selalu terbuka).
    /// </summary>
    public void MuatDariSave(List<string> daftarId)
    {
        PastikanDaftarBahanTerisi();
        bahanTerbuka.Clear();

        foreach (var b in semuaBahan)
        {
            if (b != null && b.tersediaDiAwal && !string.IsNullOrEmpty(b.id))
                bahanTerbuka.Add(b.id);
        }

        if (daftarId != null)
        {
            foreach (var id in daftarId)
            {
                if (!string.IsNullOrEmpty(id))
                    bahanTerbuka.Add(id);
            }
        }

        OnBahanBerubah?.Invoke();
    }

    /// <summary>
    /// Mengambil daftar ID bahan yang sudah dimiliki untuk disimpan ke JSON.
    /// </summary>
    public List<string> EksporUntukSave()
    {
        return new List<string>(bahanTerbuka);
    }

    public bool SudahDibeli(BahanData b)
    {
        return b != null && SudahDibeli(b.id);
    }

    public bool SudahDibeli(string id)
    {
        return !string.IsNullOrEmpty(id) && bahanTerbuka.Contains(id);
    }

    public bool BisaDibeli(BahanData b, int levelToko, int uangToko)
    {
        if (b == null || SudahDibeli(b)) return false;
        return levelToko >= b.levelMinimum && uangToko >= b.hargaBeli;
    }

    /// <summary>
    /// Membuka bahan setelah pembayaran divalidasi oleh GameManager.
    /// </summary>
    public void BukaBahan(BahanData b)
    {
        if (b == null || string.IsNullOrEmpty(b.id)) return;
        if (bahanTerbuka.Add(b.id))
            OnBahanBerubah?.Invoke();
    }

    /// <summary>
    /// True jika seluruh bahan wajib resep sudah dimiliki pemain.
    /// </summary>
    public bool ApakahResepTersedia(ResepData resep)
    {
        if (resep == null || resep.bahanWajib == null || resep.bahanWajib.Count == 0)
            return false;

        foreach (var b in resep.bahanWajib)
        {
            if (b == null || !SudahDibeli(b))
                return false;
        }
        return true;
    }

    /// <summary>
    /// Mengembalikan hanya resep yang seluruh bahannya sudah dibuka pemain.
    /// </summary>
    public List<ResepData> AmbilResepTersedia(List<ResepData> daftarSemuaResep)
    {
        var hasil = new List<ResepData>();
        if (daftarSemuaResep == null) return hasil;

        foreach (var r in daftarSemuaResep)
        {
            if (ApakahResepTersedia(r))
                hasil.Add(r);
        }
        return hasil;
    }

    /// <summary>
    /// Mengambil daftar level tier unik secara berurutan (0, 5, 10, 15, ...).
    /// </summary>
    public List<int> AmbilDaftarLevelTier()
    {
        return semuaBahan
            .Where(b => b != null)
            .Select(b => b.levelMinimum)
            .Distinct()
            .OrderBy(lvl => lvl)
            .ToList();
    }

    /// <summary>
    /// Mengambil semua bahan pada tier level tertentu.
    /// </summary>
    public List<BahanData> AmbilBahanByLevel(int levelMinimum)
    {
        return semuaBahan
            .Where(b => b != null && b.levelMinimum == levelMinimum)
            .OrderBy(b => b.hargaBeli)
            .ThenBy(b => b.id)
            .ToList();
    }

    /// <summary>
    /// True jika ada bahan yang terbuka tepat di level tersebut (misal Lv 5, 10, 15, 20, 25, 30).
    /// </summary>
    public bool AdaBahanDiLevel(int level)
    {
        foreach (var b in semuaBahan)
        {
            if (b != null && !b.tersediaDiAwal && b.levelMinimum == level)
                return true;
        }
        return false;
    }

    /// <summary>
    /// True jika ada minimal 1 bahan terkunci yang level dan uangnya sudah cukup untuk dibeli.
    /// </summary>
    public bool AdaBahanSiapBeli(int levelToko, int uangToko)
    {
        foreach (var b in semuaBahan)
        {
            if (BisaDibeli(b, levelToko, uangToko))
                return true;
        }
        return false;
    }
}