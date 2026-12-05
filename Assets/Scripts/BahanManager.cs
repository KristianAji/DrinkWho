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
    private readonly Dictionary<string, int> stokBahan = new Dictionary<string, int>();

    // Dipanggil setiap kali ada bahan baru yang terbuka, stok berubah, atau data dimuat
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
    /// Mengembalikan daftar bahan ke kondisi awal (hanya Tier 0 / tersediaDiAwal) dengan stok awal.
    /// </summary>
    public void ResetKeAwal()
    {
        PastikanDaftarBahanTerisi();
        bahanTerbuka.Clear();
        stokBahan.Clear();

        foreach (var b in semuaBahan)
        {
            if (b != null && b.tersediaDiAwal && !string.IsNullOrEmpty(b.id))
            {
                bahanTerbuka.Add(b.id);
                stokBahan[b.id] = Mathf.Max(1, b.stokAwal);
            }
        }

        OnBahanBerubah?.Invoke();
    }

    /// <summary>
    /// Memuat daftar ID bahan dan stok dari SaveSystem (tetap memastikan Tier 0 selalu terbuka).
    /// </summary>
    public void MuatDariSave(List<string> daftarId, List<EntriStokBahan> daftarStok = null)
    {
        PastikanDaftarBahanTerisi();
        bahanTerbuka.Clear();
        stokBahan.Clear();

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

        if (daftarStok != null)
        {
            foreach (var entri in daftarStok)
            {
                if (entri != null && !string.IsNullOrEmpty(entri.id))
                    stokBahan[entri.id] = Mathf.Max(0, entri.stok);
            }
        }

        // Pastikan semua bahan yang terbuka memiliki entri stok (kompatibel dengan save lama)
        foreach (var id in bahanTerbuka)
        {
            if (!stokBahan.ContainsKey(id))
            {
                var data = CariBahan(id);
                stokBahan[id] = data != null ? Mathf.Max(1, data.stokAwal) : 10;
            }
        }

        OnBahanBerubah?.Invoke();
    }

    BahanData CariBahan(string id)
    {
        foreach (var b in semuaBahan)
        {
            if (b != null && b.id == id) return b;
        }
        return null;
    }

    /// <summary>
    /// Mengambil daftar ID bahan yang sudah dimiliki untuk disimpan ke JSON.
    /// </summary>
    public List<string> EksporUntukSave()
    {
        return new List<string>(bahanTerbuka);
    }

    /// <summary>
    /// Mengambil daftar stok bahan untuk disimpan ke JSON.
    /// </summary>
    public List<EntriStokBahan> EksporStokUntukSave()
    {
        var hasil = new List<EntriStokBahan>();
        foreach (var kv in stokBahan)
        {
            hasil.Add(new EntriStokBahan { id = kv.Key, stok = kv.Value });
        }
        return hasil;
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
        bool baru = bahanTerbuka.Add(b.id);
        if (!stokBahan.ContainsKey(b.id))
            stokBahan[b.id] = Mathf.Max(1, b.stokAwal);
        if (baru)
        {
            AchievementManager.TambahProgres("researcher", 1);
            OnBahanBerubah?.Invoke();
        }
    }

    public int AmbilStok(BahanData b)
    {
        return b != null ? AmbilStok(b.id) : 0;
    }

    public int AmbilStok(string id)
    {
        if (string.IsNullOrEmpty(id) || !SudahDibeli(id)) return 0;
        return stokBahan.TryGetValue(id, out int s) ? s : 0;
    }

    public bool AdaStok(BahanData b)
    {
        return SudahDibeli(b) && AmbilStok(b) > 0;
    }

    public int KurangiStok(BahanData b, int jumlah = 1)
    {
        if (b == null || string.IsNullOrEmpty(b.id) || !SudahDibeli(b.id)) return 0;
        int baru = Mathf.Max(0, AmbilStok(b.id) - Mathf.Max(1, jumlah));
        stokBahan[b.id] = baru;
        OnBahanBerubah?.Invoke();
        return baru;
    }

    public bool BisaRestock(BahanData b, int uangToko)
    {
        if (b == null || !SudahDibeli(b)) return false;
        return AmbilStok(b) < Mathf.Max(1, b.stokMaks) && uangToko >= b.HargaRestockEfektif;
    }

    public void TambahStok(BahanData b, int jumlah)
    {
        if (b == null || string.IsNullOrEmpty(b.id) || !SudahDibeli(b.id)) return;
        int maks = Mathf.Max(1, b.stokMaks);
        stokBahan[b.id] = Mathf.Clamp(AmbilStok(b.id) + Mathf.Max(1, jumlah), 0, maks);
        OnBahanBerubah?.Invoke();
    }

    public bool AdaBahanStokHabis()
    {
        foreach (var b in semuaBahan)
        {
            if (b != null && SudahDibeli(b) && AmbilStok(b) <= 0)
                return true;
        }
        return false;
    }

    public bool ApakahResepAdaStok(ResepData resep)
    {
        if (!ApakahResepTersedia(resep)) return false;
        foreach (var b in resep.bahanWajib)
        {
            if (b == null || !AdaStok(b)) return false;
        }
        return true;
    }

    public List<ResepData> AmbilResepAdaStok(List<ResepData> daftarSemuaResep)
    {
        var hasil = new List<ResepData>();
        if (daftarSemuaResep == null) return hasil;

        foreach (var r in daftarSemuaResep)
        {
            if (ApakahResepAdaStok(r))
                hasil.Add(r);
        }
        return hasil;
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