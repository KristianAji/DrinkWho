using UnityEngine;

/// <summary>
/// Menyimpan progres pencapaian (Achievement) permanen pemain menggunakan PlayerPrefs.
/// </summary>
public static class AchievementManager
{
    public struct DataPencapaian
    {
        public string id;
        public string judul;
        public string deskripsi;
        public int target;
        public bool formatRupiah;

        public DataPencapaian(string id, string judul, string deskripsi, int target, bool formatRupiah = false)
        {
            this.id = id;
            this.judul = judul;
            this.deskripsi = deskripsi;
            this.target = target;
            this.formatRupiah = formatRupiah;
        }
    }

    public static readonly DataPencapaian[] Daftar =
    {
        new DataPencapaian("first_day", "Langkah Pertama", "Selesaikan 1 hari berjualan di kedai.", 1),
        new DataPencapaian("healthy_drinks", "Racikan Sehat", "Sajikan 10 minuman sehat Grade A atau B.", 10),
        new DataPencapaian("five_star", "Kedai Bintang 5", "Capai rating 5 bintang untuk kedaimu.", 1),
        new DataPencapaian("good_ending", "Kedai yang Dipercaya", "Raih Good Ending & Sertifikat Kedai Sehat.", 1),
        new DataPencapaian("bad_ending", "Pelajaran Berharga", "Alami Bad Ending dan bangkit lagi.", 1),
        new DataPencapaian("researcher", "Peneliti Bahan", "Buka 5 bahan baru di menu Penelitian.", 5),
        new DataPencapaian("quiz_master", "Cerdas Gizi & Alam", "Jawab benar 3 kuis kilat di layar Rekap.", 3),
        new DataPencapaian("tycoon", "Juragan Minuman", "Kumpulkan total pendapatan Rp 100.000.", 100000, true)
    };

    const string PREFIX = "DW_ACH_";

    public static int AmbilProgres(string id)
    {
        return PlayerPrefs.GetInt(PREFIX + id, 0);
    }

    public static bool ApakahTerbuka(string id)
    {
        for (int i = 0; i < Daftar.Length; i++)
        {
            if (Daftar[i].id == id)
                return AmbilProgres(id) >= Daftar[i].target;
        }
        return false;
    }

    public static void Buka(string id)
    {
        for (int i = 0; i < Daftar.Length; i++)
        {
            if (Daftar[i].id == id)
            {
                SetProgresMaks(id, Daftar[i].target);
                return;
            }
        }
    }

    public static void TambahProgres(string id, int jumlah)
    {
        if (jumlah <= 0) return;
        for (int i = 0; i < Daftar.Length; i++)
        {
            if (Daftar[i].id == id)
            {
                int baru = Mathf.Min(Daftar[i].target, AmbilProgres(id) + jumlah);
                PlayerPrefs.SetInt(PREFIX + id, baru);
                PlayerPrefs.Save();
                return;
            }
        }
    }

    public static void SetProgresMaks(string id, int nilai)
    {
        for (int i = 0; i < Daftar.Length; i++)
        {
            if (Daftar[i].id == id)
            {
                int saatIni = AmbilProgres(id);
                int baru = Mathf.Clamp(Mathf.Max(saatIni, nilai), 0, Daftar[i].target);
                if (baru != saatIni)
                {
                    PlayerPrefs.SetInt(PREFIX + id, baru);
                    PlayerPrefs.Save();
                }
                return;
            }
        }
    }

    public static int HitungTerbuka()
    {
        int total = 0;
        for (int i = 0; i < Daftar.Length; i++)
        {
            if (AmbilProgres(Daftar[i].id) >= Daftar[i].target)
                total++;
        }
        return total;
    }
}
