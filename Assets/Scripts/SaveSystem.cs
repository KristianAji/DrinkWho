using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class EntriStokBahan
{
    public string id;
    public int stok;
}

[System.Serializable]
public class EntriTugasSimpan
{
    public string id;
    public int progres;
    public bool sudahDiklaim;
}

/// <summary>
/// Struktur data yang disimpan ke file JSON per slot.
/// </summary>
[System.Serializable]
public class DataSimpan
{
    public int slotId = 1;
    public string tanggalSimpan = "";
    public int hariKe = 1;
    public float kesehatan = 50f;
    public float reputasi = 50f;
    public int hariGagalBerturut = 0;
    public int exp = 0;
    public int uang = 0;
    public int resepTerbuka = 0;
    public bool upgradeTimer = false;

    // --- Tambahan Tech Tree & Level ---
    public int level = 1;
    public List<string> bahanDibeli = new List<string>();

    // --- Tambahan Sistem Stok Bahan ---
    public List<EntriStokBahan> stokBahan = new List<EntriStokBahan>();

    // --- Status Menang Mode Endless ---
    public bool sudahMenangEndless = false;

    // --- Sistem Tugas Harian & Mingguan ---
    public int hariTugasTerakhir = 0;
    public int mingguTugasTerakhir = 0;
    public List<EntriTugasSimpan> tugasHarian = new List<EntriTugasSimpan>();
    public List<EntriTugasSimpan> tugasMingguan = new List<EntriTugasSimpan>();
    public List<string> resepUnikHariIni = new List<string>();
}

/// <summary>
/// Sistem penyimpanan berbasis multi-slot (3 Slot) dalam format JSON.
/// Lokasi file tersimpan di Application.persistentDataPath.
/// </summary>
public static class SaveSystem
{
    public const int JUMLAH_SLOT = 3;

    private const string KUNCI_SLOT_AKTIF = "DW_slot_aktif";
    private const string KUNCI_LEGACY_SELESAI = "DW_legacy_migrasi_selesai";
    private const string NAMA_PREFIX = "drinkwho_save_slot_";
    private const string NAMA_LEGACY = "drinkwho_save.json";

    // Diset true oleh MainMenu saat menekan Resume atau Muat Slot, lalu dibaca oleh GameManager
    public static bool LanjutDariSave;

    /// <summary>
    /// Slot penyimpanan yang sedang dimainkan (1, 2, atau 3).
    /// Disimpan di PlayerPrefs agar selalu mengingat slot terakhir yang dimainkan.
    /// </summary>
    public static int SlotAktif
    {
        get => PlayerPrefs.GetInt(KUNCI_SLOT_AKTIF, 1);
        set
        {
            PlayerPrefs.SetInt(KUNCI_SLOT_AKTIF, Mathf.Clamp(value, 1, JUMLAH_SLOT));
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Mengambil path lengkap file JSON berdasarkan nomor slot.
    /// </summary>
    public static string LokasiFile(int slot = -1)
    {
        if (slot < 1 || slot > JUMLAH_SLOT) slot = SlotAktif;
        return Path.Combine(Application.persistentDataPath, $"{NAMA_PREFIX}{slot}.json");
    }

    /// <summary>
    /// Migrasi SEKALI dari file save versi lama (drinkwho_save.json) ke Slot 1.
    /// Setelah diproses, file lama diganti namanya menjadi .migrated agar tidak disalin lagi
    /// (sebelumnya Slot 1 yang sudah dihapus selalu muncul kembali).
    /// </summary>
    private static void CekMigrasiLegacy()
    {
        if (PlayerPrefs.GetInt(KUNCI_LEGACY_SELESAI, 0) == 1) return;

        try
        {
            string fileLegacy = Path.Combine(Application.persistentDataPath, NAMA_LEGACY);

            if (File.Exists(fileLegacy))
            {
                string fileSlot1 = LokasiFile(1);

                // Jangan menimpa Slot 1 yang sudah ada
                if (!File.Exists(fileSlot1))
                {
                    File.Copy(fileLegacy, fileSlot1);
                    Debug.Log("[SaveSystem] Berhasil migrasi save legacy ke Slot 1.");
                }

                // Pensiunkan file lama apa pun hasilnya
                string cadangan = fileLegacy + ".migrated";
                if (File.Exists(cadangan)) File.Delete(cadangan);
                File.Move(fileLegacy, cadangan);
            }

            PlayerPrefs.SetInt(KUNCI_LEGACY_SELESAI, 1);
            PlayerPrefs.Save();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SaveSystem] Migrasi save legacy gagal: " + e.Message);
        }
    }

    /// <summary>
    /// Mengecek apakah ada data tersimpan di slot tertentu (default: SlotAktif).
    /// </summary>
    public static bool Ada(int slot = -1)
    {
        CekMigrasiLegacy();
        if (slot < 1 || slot > JUMLAH_SLOT) slot = SlotAktif;
        return File.Exists(LokasiFile(slot));
    }

    /// <summary>
    /// Mengecek apakah ada setidaknya satu slot yang memiliki save data.
    /// </summary>
    public static bool AdaSatuPun()
    {
        CekMigrasiLegacy();
        for (int i = 1; i <= JUMLAH_SLOT; i++)
        {
            if (File.Exists(LokasiFile(i))) return true;
        }
        return false;
    }

    /// <summary>
    /// Mengambil nomor slot pertama yang memiliki file simpanan.
    /// </summary>
    public static int SlotTersediaPertama()
    {
        CekMigrasiLegacy();
        for (int i = 1; i <= JUMLAH_SLOT; i++)
        {
            if (File.Exists(LokasiFile(i))) return i;
        }
        return 1;
    }

    /// <summary>
    /// Menyimpan data game ke slot tertentu (default: SlotAktif).
    /// </summary>
    public static void Simpan(DataSimpan data, int slot = -1)
    {
        if (slot < 1 || slot > JUMLAH_SLOT) slot = SlotAktif;
        if (data == null) return;

        data.slotId = slot;
        data.tanggalSimpan = System.DateTime.Now.ToString("dd/MM/yyyy HH:mm");

        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(LokasiFile(slot), json);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveSystem] Gagal menyimpan ke slot {slot}: {e.Message}");
        }
    }

    /// <summary>
    /// Memuat data game dari slot tertentu (default: SlotAktif).
    /// </summary>
    public static bool Muat(out DataSimpan data, int slot = -1)
    {
        data = null;
        CekMigrasiLegacy();
        if (slot < 1 || slot > JUMLAH_SLOT) slot = SlotAktif;

        if (!Ada(slot)) return false;

        try
        {
            string json = File.ReadAllText(LokasiFile(slot));
            data = JsonUtility.FromJson<DataSimpan>(json);
            if (data != null)
            {
                if (data.level < 1) data.level = 1;
                if (data.bahanDibeli == null) data.bahanDibeli = new List<string>();
                if (data.stokBahan == null) data.stokBahan = new List<EntriStokBahan>();
                if (data.tugasHarian == null) data.tugasHarian = new List<EntriTugasSimpan>();
                if (data.tugasMingguan == null) data.tugasMingguan = new List<EntriTugasSimpan>();
                if (data.resepUnikHariIni == null) data.resepUnikHariIni = new List<string>();
            }
            return data != null;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[SaveSystem] Save slot {slot} rusak: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Menghapus file simpanan di slot tertentu (default: SlotAktif)
    /// dan menghapus progres resep terkait slot tersebut.
    /// </summary>
    public static void Hapus(int slot = -1)
    {
        if (slot < 1 || slot > JUMLAH_SLOT) slot = SlotAktif;

        if (Ada(slot))
        {
            try
            {
                File.Delete(LokasiFile(slot));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Gagal menghapus save slot {slot}: {e.Message}");
            }
        }

        // Hapus juga bintang resep untuk slot ini
        KemajuanResep.HapusSemuaResepSlot(slot);
    }
}