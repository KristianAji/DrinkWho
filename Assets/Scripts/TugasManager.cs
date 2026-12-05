using System;
using System.Collections.Generic;
using UnityEngine;

public enum JenisPeriodeTugas
{
    Harian,
    Mingguan
}

[Serializable]
public class DataTugas
{
    public string id;
    public string judul;
    public string deskripsi;
    public JenisPeriodeTugas periode;
    public int target;
    public int progres;
    public bool sudahDiklaim;
    public int hadiahUang;
    public int hadiahExp;
    public float hadiahReputasi;
    public float hadiahKesehatan;

    public bool SudahSelesai => progres >= target;
    public bool SiapDiklaim => SudahSelesai && !sudahDiklaim;

    public string FormatHadiahRingkas()
    {
        var bagian = new List<string>();
        if (hadiahUang > 0) bagian.Add($"+Rp {hadiahUang:N0}");
        if (hadiahExp > 0) bagian.Add($"+{hadiahExp} EXP");
        if (hadiahReputasi > 0f) bagian.Add($"+{hadiahReputasi:0.#} Rep");
        if (hadiahKesehatan > 0f) bagian.Add($"+{hadiahKesehatan:0.#} Kes");
        return string.Join("  |  ", bagian);
    }

    public string FormatHadiahPendek()
    {
        if (hadiahUang > 0) return $"+Rp {hadiahUang / 1000f:0.#}rb";
        if (hadiahExp > 0) return $"+{hadiahExp} EXP";
        return "+Bonus";
    }
}

/// <summary>
/// Mengelola Tugas Harian (reset tiap hari) dan Tugas Mingguan (reset tiap 7 hari).
/// Terintegrasi dengan GameManager dan SaveSystem.
/// </summary>
public class TugasManager : MonoBehaviour
{
    public static TugasManager Instance { get; private set; }

    public readonly List<DataTugas> daftarHarian = new List<DataTugas>();
    public readonly List<DataTugas> daftarMingguan = new List<DataTugas>();

    private readonly HashSet<string> resepUnikHariIni = new HashSet<string>();
    private int hariTugasTerakhir;
    private int mingguTugasTerakhir;

    public event Action OnTugasBerubah;

    static readonly string[] PoolHarian =
    {
        "harian_layani_baik",
        "harian_minuman_sehat",
        "harian_grade_a",
        "harian_menu_beragam",
        "harian_cepat_tanggap"
    };

    static readonly string[] PoolMingguan =
    {
        "minggu_layani_baik",
        "minggu_grade_a",
        "minggu_target_hari",
        "minggu_aktivitas_bahan"
    };

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void ResetKeAwal()
    {
        hariTugasTerakhir = 0;
        mingguTugasTerakhir = 0;
        daftarHarian.Clear();
        daftarMingguan.Clear();
        resepUnikHariIni.Clear();
        OnTugasBerubah?.Invoke();
    }

    public void MulaiHariBaru(int hariKe)
    {
        int hari = Mathf.Max(1, hariKe);
        int minggu = ((hari - 1) / 7) + 1;
        bool adaPerubahan = false;

        if (hariTugasTerakhir != hari || daftarHarian.Count == 0)
        {
            hariTugasTerakhir = hari;
            resepUnikHariIni.Clear();
            BangunDaftarHarian(hari);
            adaPerubahan = true;
        }

        if (mingguTugasTerakhir != minggu || daftarMingguan.Count == 0)
        {
            mingguTugasTerakhir = minggu;
            BangunDaftarMingguan(minggu);
            adaPerubahan = true;
        }

        if (adaPerubahan)
            OnTugasBerubah?.Invoke();
    }

    void BangunDaftarHarian(int hari)
    {
        daftarHarian.Clear();
        int start = (hari - 1) % PoolHarian.Length;
        for (int i = 0; i < 3; i++)
        {
            string id = PoolHarian[(start + i * 2) % PoolHarian.Length];
            daftarHarian.Add(BuatTemplateTugas(id, hari));
        }
    }

    void BangunDaftarMingguan(int minggu)
    {
        daftarMingguan.Clear();
        int start = (minggu - 1) % PoolMingguan.Length;
        for (int i = 0; i < 3; i++)
        {
            string id = PoolMingguan[(start + i) % PoolMingguan.Length];
            daftarMingguan.Add(BuatTemplateTugas(id, minggu));
        }
    }

    DataTugas BuatTemplateTugas(string id, int skalaPeriode)
    {
        int tahap = Mathf.Max(1, skalaPeriode);
        switch (id)
        {
            case "harian_layani_baik":
            {
                int target = Mathf.Clamp(2 + (tahap - 1) / 3, 2, 4);
                return new DataTugas
                {
                    id = id,
                    judul = "Pelayanan Ramah",
                    deskripsi = $"Layani {target} pelanggan sesuai pesanan hari ini.",
                    periode = JenisPeriodeTugas.Harian,
                    target = target,
                    hadiahUang = 3000 + target * 500,
                    hadiahExp = 20
                };
            }
            case "harian_minuman_sehat":
            {
                int target = Mathf.Clamp(2 + (tahap - 1) / 4, 2, 3);
                return new DataTugas
                {
                    id = id,
                    judul = "Racikan Bergizi",
                    deskripsi = $"Sajikan {target} minuman sehat (Grade A atau B) hari ini.",
                    periode = JenisPeriodeTugas.Harian,
                    target = target,
                    hadiahUang = 4000,
                    hadiahExp = 25,
                    hadiahKesehatan = 1.5f
                };
            }
            case "harian_grade_a":
            {
                int target = tahap >= 4 ? 2 : 1;
                return new DataTugas
                {
                    id = id,
                    judul = "Standar Bintang 5",
                    deskripsi = $"Raih Grade A sebanyak {target} kali hari ini.",
                    periode = JenisPeriodeTugas.Harian,
                    target = target,
                    hadiahUang = 4500,
                    hadiahExp = 30,
                    hadiahReputasi = 1.5f
                };
            }
            case "harian_menu_beragam":
            {
                int target = Mathf.Clamp(2 + (tahap - 1) / 5, 2, 3);
                return new DataTugas
                {
                    id = id,
                    judul = "Variasi Menu",
                    deskripsi = $"Sajikan {target} jenis minuman berbeda dengan benar hari ini.",
                    periode = JenisPeriodeTugas.Harian,
                    target = target,
                    hadiahUang = 4000,
                    hadiahExp = 25
                };
            }
            case "harian_cepat_tanggap":
                return new DataTugas
                {
                    id = id,
                    judul = "Layanan Cekatan",
                    deskripsi = "Sajikan 2 pesanan berhasil sebelum separuh waktu pelanggan habis.",
                    periode = JenisPeriodeTugas.Harian,
                    target = 2,
                    hadiahUang = 3500,
                    hadiahExp = 20,
                    hadiahReputasi = 1f
                };

            case "minggu_layani_baik":
            {
                int target = Mathf.Clamp(16 + (tahap - 1) * 4, 16, 28);
                return new DataTugas
                {
                    id = id,
                    judul = "Kedai Ramai",
                    deskripsi = $"Layani {target} pelanggan sesuai pesanan dalam minggu ini.",
                    periode = JenisPeriodeTugas.Mingguan,
                    target = target,
                    hadiahUang = 14000,
                    hadiahExp = 70,
                    hadiahReputasi = 3f
                };
            }
            case "minggu_grade_a":
            {
                int target = Mathf.Clamp(8 + (tahap - 1) * 2, 8, 14);
                return new DataTugas
                {
                    id = id,
                    judul = "Ahli Minuman Sehat",
                    deskripsi = $"Sajikan {target} minuman Grade A selama minggu ini.",
                    periode = JenisPeriodeTugas.Mingguan,
                    target = target,
                    hadiahUang = 15000,
                    hadiahExp = 80,
                    hadiahKesehatan = 4f
                };
            }
            case "minggu_target_hari":
                return new DataTugas
                {
                    id = id,
                    judul = "Kedai Konsisten",
                    deskripsi = "Capai target pelanggan harian sebanyak 4 hari dalam minggu ini.",
                    periode = JenisPeriodeTugas.Mingguan,
                    target = 4,
                    hadiahUang = 16000,
                    hadiahExp = 90,
                    hadiahReputasi = 3f,
                    hadiahKesehatan = 3f
                };
            case "minggu_aktivitas_bahan":
            default:
                return new DataTugas
                {
                    id = "minggu_aktivitas_bahan",
                    judul = "Belanja & Stok Dapur",
                    deskripsi = "Beli bahan baru atau isi ulang stok sebanyak 2 kali minggu ini.",
                    periode = JenisPeriodeTugas.Mingguan,
                    target = 2,
                    hadiahUang = 12000,
                    hadiahExp = 60,
                    hadiahReputasi = 2.5f
                };
        }
    }

    public void CatatSajian(ResepData resep, char grade, bool racikanBerhasil, float sisaRasioWaktu)
    {
        if (!racikanBerhasil) return;

        bool berubah = false;
        berubah |= TambahProgres("harian_layani_baik", 1);
        berubah |= TambahProgres("minggu_layani_baik", 1);

        char g = char.ToUpper(grade);
        if (g == 'A' || g == 'B')
            berubah |= TambahProgres("harian_minuman_sehat", 1);

        if (g == 'A')
        {
            berubah |= TambahProgres("harian_grade_a", 1);
            berubah |= TambahProgres("minggu_grade_a", 1);
        }

        if (sisaRasioWaktu >= 0.5f)
            berubah |= TambahProgres("harian_cepat_tanggap", 1);

        if (resep != null && !string.IsNullOrEmpty(resep.namaMinuman) && resepUnikHariIni.Add(resep.namaMinuman))
            berubah |= SetProgres("harian_menu_beragam", resepUnikHariIni.Count);

        if (berubah)
            OnTugasBerubah?.Invoke();
    }

    public void CatatAkhirHari(bool targetTercapai)
    {
        if (!targetTercapai) return;
        if (TambahProgres("minggu_target_hari", 1))
            OnTugasBerubah?.Invoke();
    }

    public void CatatAktivitasBahan()
    {
        if (TambahProgres("minggu_aktivitas_bahan", 1))
            OnTugasBerubah?.Invoke();
    }

    bool TambahProgres(string id, int jumlah)
    {
        bool ada = false;
        ada |= UpdateProgresList(daftarHarian, id, jumlah, false);
        ada |= UpdateProgresList(daftarMingguan, id, jumlah, false);
        return ada;
    }

    bool SetProgres(string id, int nilai)
    {
        bool ada = false;
        ada |= UpdateProgresList(daftarHarian, id, nilai, true);
        ada |= UpdateProgresList(daftarMingguan, id, nilai, true);
        return ada;
    }

    static bool UpdateProgresList(List<DataTugas> list, string id, int nilai, bool setLangsung)
    {
        for (int i = 0; i < list.Count; i++)
        {
            var t = list[i];
            if (t == null || t.id != id || t.progres >= t.target) continue;
            int baru = setLangsung ? Mathf.Min(t.target, nilai) : Mathf.Min(t.target, t.progres + nilai);
            if (baru != t.progres)
            {
                t.progres = baru;
                return true;
            }
        }
        return false;
    }

    public bool Klaim(DataTugas tugas)
    {
        if (tugas == null || !tugas.SiapDiklaim) return false;
        if (GameManager.Instance == null) return false;

        tugas.sudahDiklaim = true;
        GameManager.Instance.BeriHadiahTugas(tugas.hadiahUang, tugas.hadiahExp, tugas.hadiahReputasi, tugas.hadiahKesehatan);
        OnTugasBerubah?.Invoke();
        return true;
    }

    public int JumlahSiapDiklaim(JenisPeriodeTugas periode)
    {
        var list = periode == JenisPeriodeTugas.Harian ? daftarHarian : daftarMingguan;
        int total = 0;
        foreach (var t in list)
            if (t != null && t.SiapDiklaim) total++;
        return total;
    }

    public int TotalSiapDiklaim() => JumlahSiapDiklaim(JenisPeriodeTugas.Harian) + JumlahSiapDiklaim(JenisPeriodeTugas.Mingguan);

    public void MuatDariSave(DataSimpan d)
    {
        ResetKeAwal();
        if (d == null) return;

        hariTugasTerakhir = d.hariTugasTerakhir;
        mingguTugasTerakhir = d.mingguTugasTerakhir;

        if (d.resepUnikHariIni != null)
        {
            foreach (var r in d.resepUnikHariIni)
                if (!string.IsNullOrEmpty(r)) resepUnikHariIni.Add(r);
        }

        if (d.tugasHarian != null && d.tugasHarian.Count > 0 && hariTugasTerakhir > 0)
        {
            foreach (var e in d.tugasHarian)
            {
                if (e == null || string.IsNullOrEmpty(e.id)) continue;
                var t = BuatTemplateTugas(e.id, hariTugasTerakhir);
                t.progres = Mathf.Clamp(e.progres, 0, t.target);
                t.sudahDiklaim = e.sudahDiklaim;
                daftarHarian.Add(t);
            }
        }

        if (d.tugasMingguan != null && d.tugasMingguan.Count > 0 && mingguTugasTerakhir > 0)
        {
            foreach (var e in d.tugasMingguan)
            {
                if (e == null || string.IsNullOrEmpty(e.id)) continue;
                var t = BuatTemplateTugas(e.id, mingguTugasTerakhir);
                t.progres = Mathf.Clamp(e.progres, 0, t.target);
                t.sudahDiklaim = e.sudahDiklaim;
                daftarMingguan.Add(t);
            }
        }

        OnTugasBerubah?.Invoke();
    }

    public void EksporKeSave(DataSimpan d)
    {
        if (d == null) return;
        d.hariTugasTerakhir = hariTugasTerakhir;
        d.mingguTugasTerakhir = mingguTugasTerakhir;

        d.tugasHarian = new List<EntriTugasSimpan>();
        foreach (var t in daftarHarian)
        {
            if (t == null) continue;
            d.tugasHarian.Add(new EntriTugasSimpan { id = t.id, progres = t.progres, sudahDiklaim = t.sudahDiklaim });
        }

        d.tugasMingguan = new List<EntriTugasSimpan>();
        foreach (var t in daftarMingguan)
        {
            if (t == null) continue;
            d.tugasMingguan.Add(new EntriTugasSimpan { id = t.id, progres = t.progres, sudahDiklaim = t.sudahDiklaim });
        }

        d.resepUnikHariIni = new List<string>(resepUnikHariIni);
    }
}
