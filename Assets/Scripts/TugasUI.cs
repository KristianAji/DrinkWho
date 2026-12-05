using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mengatur tampilan UI Tugas Harian & Mingguan berdasarkan objek UI yang sudah disusun di scene Kasir.
/// Tidak membuat atau menata ulang objek UI di runtime (dibangun lewat SyncTugasUIEditor / scene Kasir).
/// </summary>
public class TugasUI : MonoBehaviour
{
    public static TugasUI Instance { get; private set; }

    [Serializable]
    public class BarisTugasUI
    {
        public GameObject root;
        public Image latar;
        public TMP_Text judul;
        public TMP_Text progresTeks;
        public Image barFill;
        public Button btnKlaim;
        public Image imgBtnKlaim;
        public TMP_Text teksBtnKlaim;
        public TMP_Text teksHadiah;
        [NonSerialized] public DataTugas data;
    }

    [Serializable]
    public class KartuTugasUI
    {
        public GameObject root;
        public Image latar;
        public TMP_Text judul;
        public TMP_Text deskripsi;
        public TMP_Text hadiah;
        public TMP_Text progresTeks;
        public Image barFill;
        public Button btnKlaim;
        public Image imgBtnKlaim;
        public TMP_Text teksBtnKlaim;
        [NonSerialized] public DataTugas data;
    }

    [Header("Panel Sisi Kiri (HUD Kasir)")]
    public GameObject panelHud;
    public Image bgTabHudHarian;
    public Image bgTabHudMingguan;
    public TMP_Text teksTabHudHarian;
    public TMP_Text teksTabHudMingguan;
    public Button btnTabHudHarian;
    public Button btnTabHudMingguan;
    public Button btnBukaModal;
    public GameObject badgeHudObj;
    public TMP_Text teksBadgeHud;
    public BarisTugasUI[] barisHud = new BarisTugasUI[0];

    [Header("Panel Modal Detail (Papan Tugas)")]
    public GameObject panelModal;
    public TMP_Text teksSubjudulModal;
    public Image bgTabModalHarian;
    public Image bgTabModalMingguan;
    public TMP_Text teksTabModalHarian;
    public TMP_Text teksTabModalMingguan;
    public Button btnTabModalHarian;
    public Button btnTabModalMingguan;
    public Button btnTutupModal;
    public KartuTugasUI[] kartuModal = new KartuTugasUI[0];

    public bool SedangTerbuka => panelModal != null && panelModal.activeSelf;

    private JenisPeriodeTugas tabHud = JenisPeriodeTugas.Harian;
    private JenisPeriodeTugas tabModal = JenisPeriodeTugas.Harian;
    private bool sudahSubscribe;

    static readonly Color32 WarnaKremBaris = new Color32(244, 228, 198, 255);
    static readonly Color32 WarnaKremSelesai = new Color32(228, 244, 218, 255);
    static readonly Color32 WarnaHijauKlaim = new Color32(76, 166, 76, 255);
    static readonly Color32 WarnaTabAktif = new Color32(224, 138, 46, 255);
    static readonly Color32 WarnaTabNonaktif = new Color32(126, 82, 52, 255);
    static readonly Color32 WarnaBarProgres = new Color32(226, 152, 54, 255);

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        IkatTombol();
        if (panelModal != null) panelModal.SetActive(false);
        SubscribeManager();
        Segarkan();
    }

    void OnEnable()
    {
        SubscribeManager();
    }

    void OnDestroy()
    {
        if (sudahSubscribe && TugasManager.Instance != null)
        {
            TugasManager.Instance.OnTugasBerubah -= Segarkan;
            sudahSubscribe = false;
        }
        if (Instance == this) Instance = null;
    }

    void SubscribeManager()
    {
        if (sudahSubscribe || TugasManager.Instance == null) return;
        TugasManager.Instance.OnTugasBerubah += Segarkan;
        sudahSubscribe = true;
    }

    void IkatTombol()
    {
        if (btnTabHudHarian != null)
        {
            btnTabHudHarian.onClick.RemoveAllListeners();
            btnTabHudHarian.onClick.AddListener(() => PilihTabHud(JenisPeriodeTugas.Harian));
        }

        if (btnTabHudMingguan != null)
        {
            btnTabHudMingguan.onClick.RemoveAllListeners();
            btnTabHudMingguan.onClick.AddListener(() => PilihTabHud(JenisPeriodeTugas.Mingguan));
        }

        if (btnBukaModal != null)
        {
            btnBukaModal.onClick.RemoveAllListeners();
            btnBukaModal.onClick.AddListener(BukaModal);
        }

        if (btnTabModalHarian != null)
        {
            btnTabModalHarian.onClick.RemoveAllListeners();
            btnTabModalHarian.onClick.AddListener(() => PilihTabModal(JenisPeriodeTugas.Harian));
        }

        if (btnTabModalMingguan != null)
        {
            btnTabModalMingguan.onClick.RemoveAllListeners();
            btnTabModalMingguan.onClick.AddListener(() => PilihTabModal(JenisPeriodeTugas.Mingguan));
        }

        if (btnTutupModal != null)
        {
            btnTutupModal.onClick.RemoveAllListeners();
            btnTutupModal.onClick.AddListener(TutupModal);
        }

        if (barisHud != null)
        {
            for (int i = 0; i < barisHud.Length; i++)
            {
                var baris = barisHud[i];
                if (baris != null && baris.btnKlaim != null)
                {
                    baris.btnKlaim.onClick.RemoveAllListeners();
                    baris.btnKlaim.onClick.AddListener(() => KlaimBaris(baris.data));
                }
            }
        }

        if (kartuModal != null)
        {
            for (int i = 0; i < kartuModal.Length; i++)
            {
                var kartu = kartuModal[i];
                if (kartu != null && kartu.btnKlaim != null)
                {
                    kartu.btnKlaim.onClick.RemoveAllListeners();
                    kartu.btnKlaim.onClick.AddListener(() => KlaimBaris(kartu.data));
                }
            }
        }
    }

    void PilihTabHud(JenisPeriodeTugas tab)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        tabHud = tab;
        Segarkan();
    }

    void PilihTabModal(JenisPeriodeTugas tab)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        tabModal = tab;
        Segarkan();
    }

    public void BukaModal()
    {
        if (panelModal == null) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();

        tabModal = tabHud;
        panelModal.transform.SetAsLastSibling();
        panelModal.SetActive(true);
        Time.timeScale = 0f;
        Segarkan();
    }

    public void TutupModal()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        if (panelModal != null) panelModal.SetActive(false);

        bool bukuMasihBuka = BukuResep.Instance != null &&
                             BukuResep.Instance.panelBuku != null &&
                             BukuResep.Instance.panelBuku.activeSelf;
        bool techTreeMasihBuka = TechTreeUI.Instance != null &&
                                 TechTreeUI.Instance.panelTechTree != null &&
                                 TechTreeUI.Instance.panelTechTree.activeSelf;
        var pause = FindAnyObjectByType<PauseManager>();
        bool pauseMasihBuka = pause != null && pause.panelPause != null && pause.panelPause.activeSelf;

        Time.timeScale = (bukuMasihBuka || techTreeMasihBuka || pauseMasihBuka) ? 0f : 1f;
    }

    void KlaimBaris(DataTugas data)
    {
        if (data == null || TugasManager.Instance == null) return;
        if (TugasManager.Instance.Klaim(data))
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        }
    }

    public void Segarkan()
    {
        var tm = TugasManager.Instance;
        if (tm == null) return;

        int siapHarian = tm.JumlahSiapDiklaim(JenisPeriodeTugas.Harian);
        int siapMingguan = tm.JumlahSiapDiklaim(JenisPeriodeTugas.Mingguan);
        int totalSiap = siapHarian + siapMingguan;

        // 1. Segarkan Panel HUD Kiri
        if (badgeHudObj != null)
        {
            badgeHudObj.SetActive(totalSiap > 0);
            if (teksBadgeHud != null) teksBadgeHud.text = totalSiap.ToString();
        }

        if (bgTabHudHarian != null) bgTabHudHarian.color = tabHud == JenisPeriodeTugas.Harian ? WarnaTabAktif : WarnaTabNonaktif;
        if (bgTabHudMingguan != null) bgTabHudMingguan.color = tabHud == JenisPeriodeTugas.Mingguan ? WarnaTabAktif : WarnaTabNonaktif;
        if (teksTabHudHarian != null) teksTabHudHarian.text = siapHarian > 0 ? $"Harian ({siapHarian})" : "Harian";
        if (teksTabHudMingguan != null) teksTabHudMingguan.text = siapMingguan > 0 ? $"Minggu ({siapMingguan})" : "Minggu";

        var listHud = tabHud == JenisPeriodeTugas.Harian ? tm.daftarHarian : tm.daftarMingguan;
        if (barisHud != null)
        {
            for (int i = 0; i < barisHud.Length; i++)
            {
                var b = barisHud[i];
                if (b == null || b.root == null) continue;
                if (i >= listHud.Count || listHud[i] == null)
                {
                    b.root.SetActive(false);
                    continue;
                }

                b.root.SetActive(true);
                var d = listHud[i];
                b.data = d;

                if (b.judul != null) b.judul.text = d.judul;
                if (b.progresTeks != null) b.progresTeks.text = $"{d.progres}/{d.target}";

                float rasio = d.target > 0 ? Mathf.Clamp01(d.progres / (float)d.target) : 0f;
                if (b.barFill != null)
                {
                    b.barFill.fillAmount = rasio;
                    b.barFill.color = d.SudahSelesai ? WarnaHijauKlaim : WarnaBarProgres;
                }
                if (b.latar != null) b.latar.color = d.sudahDiklaim ? WarnaKremSelesai : WarnaKremBaris;

                if (d.SiapDiklaim)
                {
                    if (b.btnKlaim != null)
                    {
                        b.btnKlaim.gameObject.SetActive(true);
                        b.btnKlaim.interactable = true;
                    }
                    if (b.imgBtnKlaim != null) b.imgBtnKlaim.color = WarnaHijauKlaim;
                    if (b.teksBtnKlaim != null) b.teksBtnKlaim.text = "Klaim";
                    if (b.teksHadiah != null) b.teksHadiah.gameObject.SetActive(false);
                }
                else if (d.sudahDiklaim)
                {
                    if (b.btnKlaim != null) b.btnKlaim.gameObject.SetActive(false);
                    if (b.teksHadiah != null)
                    {
                        b.teksHadiah.gameObject.SetActive(true);
                        b.teksHadiah.text = "Selesai";
                        b.teksHadiah.color = new Color32(46, 125, 79, 255);
                    }
                }
                else
                {
                    if (b.btnKlaim != null) b.btnKlaim.gameObject.SetActive(false);
                    if (b.teksHadiah != null)
                    {
                        b.teksHadiah.gameObject.SetActive(true);
                        b.teksHadiah.text = d.FormatHadiahPendek();
                        b.teksHadiah.color = new Color32(138, 86, 36, 255);
                    }
                }
            }
        }

        // 2. Segarkan Modal Detail jika terbuka
        if (panelModal != null && panelModal.activeSelf && kartuModal != null)
        {
            if (teksSubjudulModal != null && GameManager.Instance != null)
            {
                int hari = Mathf.Max(1, GameManager.Instance.HariSaatIni);
                int minggu = ((hari - 1) / 7) + 1;
                int hariMinggu = ((hari - 1) % 7) + 1;
                teksSubjudulModal.text = $"Hari {hari}   •   Minggu ke-{minggu} (Hari {hariMinggu}/7)";
            }

            if (bgTabModalHarian != null) bgTabModalHarian.color = tabModal == JenisPeriodeTugas.Harian ? WarnaTabAktif : WarnaTabNonaktif;
            if (bgTabModalMingguan != null) bgTabModalMingguan.color = tabModal == JenisPeriodeTugas.Mingguan ? WarnaTabAktif : WarnaTabNonaktif;
            if (teksTabModalHarian != null) teksTabModalHarian.text = siapHarian > 0 ? $"TUGAS HARIAN ({siapHarian})" : "TUGAS HARIAN";
            if (teksTabModalMingguan != null) teksTabModalMingguan.text = siapMingguan > 0 ? $"TUGAS MINGGUAN ({siapMingguan})" : "TUGAS MINGGUAN";

            var listModal = tabModal == JenisPeriodeTugas.Harian ? tm.daftarHarian : tm.daftarMingguan;
            for (int i = 0; i < kartuModal.Length; i++)
            {
                var k = kartuModal[i];
                if (k == null || k.root == null) continue;
                if (i >= listModal.Count || listModal[i] == null)
                {
                    k.root.SetActive(false);
                    continue;
                }

                k.root.SetActive(true);
                var d = listModal[i];
                k.data = d;

                if (k.judul != null) k.judul.text = d.judul;
                if (k.deskripsi != null) k.deskripsi.text = d.deskripsi;
                if (k.progresTeks != null) k.progresTeks.text = $"{d.progres} / {d.target}";
                if (k.hadiah != null) k.hadiah.text = "Hadiah: " + d.FormatHadiahRingkas();

                float rasio = d.target > 0 ? Mathf.Clamp01(d.progres / (float)d.target) : 0f;
                if (k.barFill != null)
                {
                    k.barFill.fillAmount = rasio;
                    k.barFill.color = d.SudahSelesai ? WarnaHijauKlaim : WarnaBarProgres;
                }
                if (k.latar != null) k.latar.color = d.sudahDiklaim ? WarnaKremSelesai : WarnaKremBaris;

                if (d.SiapDiklaim)
                {
                    if (k.btnKlaim != null) k.btnKlaim.interactable = true;
                    if (k.imgBtnKlaim != null) k.imgBtnKlaim.color = WarnaHijauKlaim;
                    if (k.teksBtnKlaim != null) k.teksBtnKlaim.text = "KLAIM HADIAH";
                }
                else if (d.sudahDiklaim)
                {
                    if (k.btnKlaim != null) k.btnKlaim.interactable = false;
                    if (k.imgBtnKlaim != null) k.imgBtnKlaim.color = new Color32(138, 152, 134, 255);
                    if (k.teksBtnKlaim != null) k.teksBtnKlaim.text = "SUDAH DIKLAIM";
                }
                else
                {
                    if (k.btnKlaim != null) k.btnKlaim.interactable = false;
                    if (k.imgBtnKlaim != null) k.imgBtnKlaim.color = new Color32(168, 148, 126, 255);
                    if (k.teksBtnKlaim != null) k.teksBtnKlaim.text = "BELUM SELESAI";
                }
            }
        }
    }
}
