using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// Mengelola tampilan modal/dialog "Pilih Data Permainan" (Load Game / Multi-Slot).
/// Menampilkan 3 kartu slot penyimpanan, memungkinkan pemain melanjutkan atau membuat game baru per slot.
/// Game BARU melewati scene Intro lebih dulu; melanjutkan slot langsung ke game.
/// </summary>
public class PanelLoadGame : MonoBehaviour
{
    [Header("Nama Scene")]
    [Tooltip("Scene tujuan saat bermain. Default ke Kasir.")]
    [SerializeField] private string namaSceneGame = "Kasir";
    [Tooltip("Scene intro yang diputar sebelum game baru dimulai.")]
    [SerializeField] private string namaSceneIntro = "Intro";

    [Header("Kartu Slot (Slot 1, Slot 2, Slot 3)")]
    public KartuSlotUI[] daftarKartuSlot;

    [Header("Tombol Navigasi")]
    public Button btnTutup;

    [Header("Dialog Konfirmasi Hapus")]
    public GameObject panelKonfirmasiHapus;
    public TMP_Text teksPesanHapus;
    public Button btnKonfirmasiHapusYa;
    public Button btnKonfirmasiHapusBatal;

    private int slotYangAkanDihapus = -1;

    void Awake()
    {
        if (btnTutup != null)
        {
            btnTutup.onClick.RemoveAllListeners();
            btnTutup.onClick.AddListener(Tutup);
        }

        if (btnKonfirmasiHapusBatal != null)
        {
            btnKonfirmasiHapusBatal.onClick.RemoveAllListeners();
            btnKonfirmasiHapusBatal.onClick.AddListener(TutupKonfirmasiHapus);
        }

        if (btnKonfirmasiHapusYa != null)
        {
            btnKonfirmasiHapusYa.onClick.RemoveAllListeners();
            btnKonfirmasiHapusYa.onClick.AddListener(EksekusiHapusSlot);
        }
    }

    void OnEnable()
    {
        var dialog = transform.Find("DialogBox");
        if (dialog != null) dialog.gameObject.SetActive(true);

        SegarkanSemuaSlot();
        TutupKonfirmasiHapus();
    }

    public void Buka()
    {
        gameObject.SetActive(true);

        var dialog = transform.Find("DialogBox");
        if (dialog != null) dialog.gameObject.SetActive(true);

        SegarkanSemuaSlot();
        TutupKonfirmasiHapus();
    }

    public void Tutup()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        gameObject.SetActive(false);

        // Segarkan juga tombol Resume di MainMenu jika ada
        var mm = FindAnyObjectByType<MainMenu>();
        if (mm != null) mm.SegarkanTombol();
    }

    public void SegarkanSemuaSlot()
    {
        var kartu = DapatkanKartu();

        for (int i = 0; i < kartu.Count; i++)
            kartu[i].Inisialisasi(this, i + 1);

        string nama = "";
        foreach (var k in kartu) nama += k.name + ", ";
        Debug.Log("[PanelLoadGame] " + kartu.Count + " kartu slot diinisialisasi: " + nama);
    }

    /// <summary>
    /// Daftar kartu dari Inspector, dilengkapi otomatis dengan semua KartuSlotUI di dalam panel
    /// kalau daftarnya kurang, kosong, atau berisi kartu yang sama berulang kali.
    /// </summary>
    private List<KartuSlotUI> DapatkanKartu()
    {
        var hasil = new List<KartuSlotUI>();

        if (daftarKartuSlot != null)
        {
            foreach (var k in daftarKartuSlot)
                if (k != null && !hasil.Contains(k)) hasil.Add(k);
        }

        if (hasil.Count < SaveSystem.JUMLAH_SLOT)
        {
            foreach (var k in GetComponentsInChildren<KartuSlotUI>(true))
                if (k != null && !hasil.Contains(k)) hasil.Add(k);
        }

        if (hasil.Count < SaveSystem.JUMLAH_SLOT)
        {
            Debug.LogWarning("[PanelLoadGame] Hanya " + hasil.Count + " kartu slot ditemukan (harus " +
                             SaveSystem.JUMLAH_SLOT + "). Pastikan tiap kartu punya komponen KartuSlotUI.", this);
        }

        return hasil;
    }

    /// <summary>
    /// Memuat permainan dari slot tertentu dan langsung pindah ke scene game (tanpa intro).
    /// </summary>
    public void MuatSlot(int slot)
    {
        SaveSystem.SlotAktif = slot;
        SaveSystem.LanjutDariSave = true;
        SceneManager.LoadScene(SceneTujuan());
    }

    /// <summary>
    /// Memulai permainan baru di slot tertentu, diawali scene Intro.
    /// </summary>
    public void MulaiBaruSlot(int slot)
    {
        Debug.Log("[PanelLoadGame] MulaiBaruSlot slot " + slot + ", tujuan: " + SceneTujuan() + ", intro: " + namaSceneIntro);
        SaveSystem.SlotAktif = slot;
        SaveSystem.Hapus(slot);
        SaveSystem.LanjutDariSave = false;
        AlurIntro.Mulai(SceneTujuan(), namaSceneIntro);
    }

    /// <summary>
    /// Membuka popup konfirmasi sebelum menghapus slot.
    /// </summary>
    public void MintaHapusSlot(int slot)
    {
        Debug.Log("[PanelLoadGame] MintaHapusSlot slot " + slot + ", panel konfirmasi ada? " + (panelKonfirmasiHapus != null));
        slotYangAkanDihapus = slot;
        if (panelKonfirmasiHapus != null)
        {
            panelKonfirmasiHapus.SetActive(true);
            if (teksPesanHapus != null)
            {
                teksPesanHapus.text = $"Apakah kamu yakin ingin menghapus data di <b>SLOT {slot}</b>?\n<size=80%>Data dan progres resep di slot ini akan hilang permanen.</size>";
            }
        }
        else
        {
            // Jika tidak ada panel konfirmasi, langsung hapus
            EksekusiHapusSlot();
        }
    }

    private void EksekusiHapusSlot()
    {
        if (slotYangAkanDihapus >= 1 && slotYangAkanDihapus <= SaveSystem.JUMLAH_SLOT)
        {
            int slotDihapus = slotYangAkanDihapus;
            SaveSystem.Hapus(slotDihapus);
            Debug.Log("[PanelLoadGame] Hapus slot " + slotDihapus + " selesai. Masih ada datanya? " + SaveSystem.Ada(slotDihapus));
            slotYangAkanDihapus = -1;
            TutupKonfirmasiHapus();
            SegarkanSemuaSlot();

            var mm = FindAnyObjectByType<MainMenu>();
            if (mm != null) mm.SegarkanTombol();
        }
    }

    private void TutupKonfirmasiHapus()
    {
        slotYangAkanDihapus = -1;
        if (panelKonfirmasiHapus != null)
            panelKonfirmasiHapus.SetActive(false);
    }

    private string SceneTujuan()
    {
        return Application.CanStreamedLevelBeLoaded("Kasir") ? "Kasir" : namaSceneGame;
    }
}