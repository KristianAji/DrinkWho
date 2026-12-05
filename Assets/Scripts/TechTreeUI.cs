using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class SlotTierTechTree
{
    public int nomorTier;
    public int levelMinimum;
    public Image bgHeader;
    public TMP_Text teksJudul;
}

[System.Serializable]
public class SlotKartuTechTree
{
    public BahanData bahan;
    public Image latarKartu;
    public Image ikon;
    public TMP_Text teksNama;
    public TMP_Text teksStatus;
    public Button tombol;
}

/// <summary>
/// Mengatur UI Tech Tree (Penelitian Bahan) di HUD Kasir.
/// Mendukung tampilan referensi (Info EXP + Uang, Tab Semua/Terbuka/Terkunci, Grid 5 kolom).
/// </summary>
public class TechTreeUI : MonoBehaviour
{
    public static TechTreeUI Instance { get; private set; }

    public enum FilterTab { Semua, Terbuka, Terkunci }

    [Header("Referensi Panel & Tombol")]
    public GameObject panelTechTree;
    public Button btnBukaTechTree;
    public Button btnTutupTechTree;
    public TMP_Text teksInfoHeader;

    [Header("Aset Tampilan Referensi")]
    public bool gunakanTampilanReferensi = true;
    public Sprite spriteFrameKayu;
    public Sprite spritePanelKrem;
    public Sprite spriteTombolTutup;
    public Sprite spriteInfoBarBg;
    public Sprite spritePillUang;
    public Sprite spriteBarTrack;
    public Sprite spriteBarFill;
    public Sprite spriteGembok;
    public Sprite spriteKartu;
    public Sprite spriteKartuTerkunci;
    public Sprite spriteAreaGrid;
    public Sprite spriteTabHijau;
    public Sprite spriteTabCoklat;
    public TMP_FontAsset fontUI;

    [Header("Daftar Slot Lama (Fallback)")]
    public List<SlotTierTechTree> daftarTier = new List<SlotTierTechTree>();
    public List<SlotKartuTechTree> daftarKartu = new List<SlotKartuTechTree>();

    private bool sudahSubscribe;
    private bool uiReferensiDibangun;
    private FilterTab tabAktif = FilterTab.Semua;

    // Referensi UI Referensi yang dibangun saat runtime
    private GameObject rootReferensi;
    private Image imgExpFill;
    private TMP_Text teksExpBar;
    private TMP_Text teksUangPill;
    private Image imgTabSemua, imgTabTerbuka, imgTabTerkunci;
    private TMP_Text teksTabSemua, teksTabTerbuka, teksTabTerkunci;
    private ScrollRect scrollAreaGrid;
    private Transform containerGrid;

    private class KartuReferensi
    {
        public BahanData bahan;
        public GameObject root;
        public Image latar;
        public Image ikon;
        public Image gembok;
        public TMP_Text teksNama;
        public TMP_Text teksBawah;
        public Button tombol;
    }

    private readonly List<KartuReferensi> kartuReferensi = new List<KartuReferensi>();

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
        if (btnBukaTechTree != null)
        {
            btnBukaTechTree.onClick.RemoveAllListeners();
            btnBukaTechTree.onClick.AddListener(Buka);
        }

        if (btnTutupTechTree != null)
        {
            btnTutupTechTree.onClick.RemoveAllListeners();
            btnTutupTechTree.onClick.AddListener(Tutup);
        }

        if (gunakanTampilanReferensi && panelTechTree != null)
        {
            BangunUIReferensi();
        }
        else
        {
            DaftarkanTombolKartu();
        }

        if (panelTechTree != null)
            panelTechTree.SetActive(false);

        if (BahanManager.Instance != null && !sudahSubscribe)
        {
            BahanManager.Instance.OnBahanBerubah += SegarkanJikaAktif;
            sudahSubscribe = true;
        }
    }

    void OnDestroy()
    {
        if (sudahSubscribe && BahanManager.Instance != null)
        {
            BahanManager.Instance.OnBahanBerubah -= SegarkanJikaAktif;
            sudahSubscribe = false;
        }
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    // =====================================================================
    //  Pembangun UI Referensi ("PENELITIAN BAHAN")
    // =====================================================================
    public void BangunUlangUIReferensi()
    {
        if (panelTechTree == null) return;

        var lama = panelTechTree.transform.Find("FramePenelitianBahan");
        if (lama != null)
        {
            if (Application.isPlaying) Destroy(lama.gameObject);
            else DestroyImmediate(lama.gameObject);
        }

        uiReferensiDibangun = false;
        BangunUIReferensi();

        if (!Application.isPlaying)
        {
            PerbaruiTampilanPreviewEditor();
        }
    }

    void BangunUIReferensi()
    {
        if (uiReferensiDibangun || panelTechTree == null) return;
        uiReferensiDibangun = true;

        // Jika sudah ada dari Edit Mode, hapus dulu agar bersih dan listener tombol terpasang ulang
        var lama = panelTechTree.transform.Find("FramePenelitianBahan");
        if (lama != null)
        {
            if (Application.isPlaying) Destroy(lama.gameObject);
            else DestroyImmediate(lama.gameObject);
        }

        // Sembunyikan child lama di dalam PanelTechTree tanpa menghapus referensi Inspector
        foreach (Transform child in panelTechTree.transform)
            child.gameObject.SetActive(false);

        // 1. Frame Kayu Luar (ukuran sama dengan KotakUtama lama: 0.08 s.d. 0.92)
        rootReferensi = BuatObjekUI("FramePenelitianBahan", panelTechTree.transform);
        var rtFrame = rootReferensi.GetComponent<RectTransform>();
        rtFrame.anchorMin = new Vector2(0.08f, 0.08f);
        rtFrame.anchorMax = new Vector2(0.92f, 0.92f);
        rtFrame.pivot = new Vector2(0.5f, 0.5f);
        rtFrame.offsetMin = Vector2.zero;
        rtFrame.offsetMax = Vector2.zero;

        var imgFrame = rootReferensi.AddComponent<Image>();
        imgFrame.sprite = spriteFrameKayu;
        imgFrame.type = Image.Type.Simple;
        imgFrame.preserveAspect = false;
        imgFrame.color = spriteFrameKayu != null ? Color.white : new Color(0.55f, 0.35f, 0.18f, 1f);

        // 2. Judul "PENELITIAN BAHAN"
        var objJudul = BuatObjekUI("TeksJudul", rootReferensi.transform);
        var rtJudul = objJudul.GetComponent<RectTransform>();
        rtJudul.anchorMin = new Vector2(0f, 1f);
        rtJudul.anchorMax = new Vector2(1f, 1f);
        rtJudul.pivot = new Vector2(0.5f, 1f);
        rtJudul.anchoredPosition = new Vector2(0f, -10f);
        rtJudul.sizeDelta = new Vector2(-140f, 52f);
        var tmpJudul = TambahTMP(objJudul, "PENELITIAN BAHAN", 34f, new Color32(42, 22, 8, 255), TextAlignmentOptions.Center);
        tmpJudul.fontStyle = FontStyles.Bold;

        // 3. Tombol Tutup (X Merah di kanan atas)
        var objTutup = BuatObjekUI("BtnTutupReferensi", rootReferensi.transform);
        var rtTutup = objTutup.GetComponent<RectTransform>();
        rtTutup.anchorMin = new Vector2(1f, 1f);
        rtTutup.anchorMax = new Vector2(1f, 1f);
        rtTutup.pivot = new Vector2(1f, 1f);
        rtTutup.anchoredPosition = new Vector2(14f, 14f);
        rtTutup.sizeDelta = new Vector2(78f, 78f);
        var imgTutup = objTutup.AddComponent<Image>();
        imgTutup.sprite = spriteTombolTutup;
        imgTutup.preserveAspect = true;
        imgTutup.color = spriteTombolTutup != null ? Color.white : new Color(0.85f, 0.25f, 0.22f, 1f);
        var btnTutup = objTutup.AddComponent<Button>();
        btnTutup.onClick.AddListener(Tutup);

        // 4. Panel Krem Bagian Dalam
        var objKrem = BuatObjekUI("PanelKrem", rootReferensi.transform);
        var rtKrem = objKrem.GetComponent<RectTransform>();
        rtKrem.anchorMin = Vector2.zero;
        rtKrem.anchorMax = Vector2.one;
        rtKrem.offsetMin = new Vector2(36f, 36f);
        rtKrem.offsetMax = new Vector2(-36f, -74f);
        var imgKrem = objKrem.AddComponent<Image>();
        imgKrem.sprite = spritePanelKrem;
        imgKrem.type = Image.Type.Simple;
        imgKrem.color = spritePanelKrem != null ? Color.white : new Color(0.96f, 0.92f, 0.84f, 1f);

        // 5. Info Bar (EXP Bar di kiri + Pill Uang di kanan)
        var objInfoBar = BuatObjekUI("InfoBar", objKrem.transform);
        var rtInfoBar = objInfoBar.GetComponent<RectTransform>();
        rtInfoBar.anchorMin = new Vector2(0f, 1f);
        rtInfoBar.anchorMax = new Vector2(1f, 1f);
        rtInfoBar.pivot = new Vector2(0.5f, 1f);
        rtInfoBar.anchoredPosition = new Vector2(0f, -18f);
        rtInfoBar.sizeDelta = new Vector2(-48f, 60f);
        var imgInfoBar = objInfoBar.AddComponent<Image>();
        imgInfoBar.sprite = spriteInfoBarBg;
        imgInfoBar.type = Image.Type.Simple;
        imgInfoBar.color = spriteInfoBarBg != null ? Color.white : new Color(0.76f, 0.65f, 0.52f, 0.55f);

        // 5a. EXP Bar Track
        var objExpTrack = BuatObjekUI("ExpTrack", objInfoBar.transform);
        var rtExpTrack = objExpTrack.GetComponent<RectTransform>();
        rtExpTrack.anchorMin = new Vector2(0f, 0.5f);
        rtExpTrack.anchorMax = new Vector2(0f, 0.5f);
        rtExpTrack.pivot = new Vector2(0f, 0.5f);
        rtExpTrack.anchoredPosition = new Vector2(18f, 0f);
        rtExpTrack.sizeDelta = new Vector2(360f, 36f);
        var imgTrack = objExpTrack.AddComponent<Image>();
        imgTrack.sprite = spriteBarTrack;
        imgTrack.type = Image.Type.Simple;
        imgTrack.color = spriteBarTrack != null ? Color.white : new Color(0.36f, 0.22f, 0.13f, 1f);

        // 5b. EXP Bar Fill
        var objExpFill = BuatObjekUI("ExpFill", objExpTrack.transform);
        var rtExpFill = objExpFill.GetComponent<RectTransform>();
        rtExpFill.anchorMin = Vector2.zero;
        rtExpFill.anchorMax = Vector2.one;
        rtExpFill.offsetMin = new Vector2(4f, 4f);
        rtExpFill.offsetMax = new Vector2(-4f, -4f);
        imgExpFill = objExpFill.AddComponent<Image>();
        imgExpFill.sprite = spriteBarFill != null ? spriteBarFill : spriteBarTrack;
        imgExpFill.type = Image.Type.Filled;
        imgExpFill.fillMethod = Image.FillMethod.Horizontal;
        imgExpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        imgExpFill.fillAmount = 0.65f;
        imgExpFill.color = spriteBarFill != null ? Color.white : new Color(0.97f, 0.73f, 0.22f, 1f);

        // 5c. Teks EXP + Level di sebelah kanan ExpTrack (di atas InfoBar krem, coklat tua jelas terbaca)
        var objExpTeks = BuatObjekUI("TeksExp", objInfoBar.transform);
        var rtExpTeks = objExpTeks.GetComponent<RectTransform>();
        rtExpTeks.anchorMin = new Vector2(0f, 0.5f);
        rtExpTeks.anchorMax = new Vector2(0f, 0.5f);
        rtExpTeks.pivot = new Vector2(0f, 0.5f);
        rtExpTeks.anchoredPosition = new Vector2(394f, 0f);
        rtExpTeks.sizeDelta = new Vector2(280f, 40f);
        teksExpBar = TambahTMP(objExpTeks, "EXP  Lv.1 (0/100)", 22f, new Color32(46, 24, 10, 255), TextAlignmentOptions.Left);
        teksExpBar.fontStyle = FontStyles.Bold;

        // 5d. Pill Uang di kanan
        var objPillUang = BuatObjekUI("PillUang", objInfoBar.transform);
        var rtPill = objPillUang.GetComponent<RectTransform>();
        rtPill.anchorMin = new Vector2(1f, 0.5f);
        rtPill.anchorMax = new Vector2(1f, 0.5f);
        rtPill.pivot = new Vector2(1f, 0.5f);
        rtPill.anchoredPosition = new Vector2(-18f, 0f);
        rtPill.sizeDelta = new Vector2(300f, 40f);
        var imgPill = objPillUang.AddComponent<Image>();
        imgPill.sprite = spritePillUang;
        imgPill.type = Image.Type.Simple;
        imgPill.color = spritePillUang != null ? Color.white : new Color(0.36f, 0.22f, 0.13f, 1f);

        var objUangTeks = BuatObjekUI("TeksUang", objPillUang.transform);
        var rtUangTeks = objUangTeks.GetComponent<RectTransform>();
        rtUangTeks.anchorMin = Vector2.zero;
        rtUangTeks.anchorMax = Vector2.one;
        rtUangTeks.offsetMin = new Vector2(14f, 0f);
        rtUangTeks.offsetMax = new Vector2(-14f, 0f);
        teksUangPill = TambahTMP(objUangTeks, "Uang: Rp 0", 20f, new Color32(255, 240, 205, 255), TextAlignmentOptions.Center);
        teksUangPill.fontStyle = FontStyles.Bold;

        // 6. Tab Bar ([Semua] [Terbuka] [Terkunci]) menempel di atas AreaGrid
        var objTabBar = BuatObjekUI("TabBar", objKrem.transform);
        var rtTabBar = objTabBar.GetComponent<RectTransform>();
        rtTabBar.anchorMin = new Vector2(0f, 1f);
        rtTabBar.anchorMax = new Vector2(1f, 1f);
        rtTabBar.pivot = new Vector2(0.5f, 1f);
        rtTabBar.anchoredPosition = new Vector2(0f, -94f);
        rtTabBar.sizeDelta = new Vector2(-48f, 48f);

        var hlgTab = objTabBar.AddComponent<HorizontalLayoutGroup>();
        hlgTab.spacing = 10f;
        hlgTab.childAlignment = TextAnchor.LowerLeft;
        hlgTab.childControlWidth = false;
        hlgTab.childControlHeight = false;
        hlgTab.childForceExpandWidth = false;
        hlgTab.childForceExpandHeight = false;

        BuatTab(objTabBar.transform, "TabSemua", "Semua", 175f, FilterTab.Semua, out imgTabSemua, out teksTabSemua);
        BuatTab(objTabBar.transform, "TabTerbuka", "Terbuka", 190f, FilterTab.Terbuka, out imgTabTerbuka, out teksTabTerbuka);
        BuatTab(objTabBar.transform, "TabTerkunci", "Terkunci", 195f, FilterTab.Terkunci, out imgTabTerkunci, out teksTabTerkunci);

        // 7. Area Grid Bahan (Background Coklat Muda + ScrollRect + Grid 5 Kolom)
        var objAreaGrid = BuatObjekUI("AreaGrid", objKrem.transform);
        var rtAreaGrid = objAreaGrid.GetComponent<RectTransform>();
        rtAreaGrid.anchorMin = Vector2.zero;
        rtAreaGrid.anchorMax = Vector2.one;
        rtAreaGrid.offsetMin = new Vector2(24f, 22f);
        rtAreaGrid.offsetMax = new Vector2(-24f, -142f);
        var imgAreaGrid = objAreaGrid.AddComponent<Image>();
        imgAreaGrid.sprite = spriteAreaGrid;
        imgAreaGrid.type = Image.Type.Simple;
        imgAreaGrid.color = spriteAreaGrid != null ? Color.white : new Color(0.75f, 0.62f, 0.47f, 0.85f);

        var scrollRect = objAreaGrid.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.scrollSensitivity = 35f;
        scrollAreaGrid = scrollRect;

        var objViewport = BuatObjekUI("Viewport", objAreaGrid.transform);
        var rtViewport = objViewport.GetComponent<RectTransform>();
        rtViewport.anchorMin = Vector2.zero;
        rtViewport.anchorMax = Vector2.one;
        rtViewport.offsetMin = Vector2.zero;
        rtViewport.offsetMax = Vector2.zero;
        objViewport.AddComponent<RectMask2D>();
        scrollRect.viewport = rtViewport;

        var objContent = BuatObjekUI("Content", objViewport.transform);
        var rtContent = objContent.GetComponent<RectTransform>();
        rtContent.anchorMin = new Vector2(0f, 1f);
        rtContent.anchorMax = new Vector2(1f, 1f);
        rtContent.pivot = new Vector2(0.5f, 1f);
        rtContent.anchoredPosition = Vector2.zero;
        rtContent.sizeDelta = new Vector2(0f, 0f);

        var grid = objContent.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(256f, 184f);
        grid.spacing = new Vector2(26f, 16f);
        grid.padding = new RectOffset(32, 32, 18, 18);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;
        grid.childAlignment = TextAnchor.UpperCenter;

        var csf = objContent.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.content = rtContent;
        containerGrid = objContent.transform;

        BangunKartuReferensi();
        PerbaruiTampilanTab();
    }

    void BuatTab(Transform parent, string namaObjek, string label, float lebar, FilterTab targetTab,
                 out Image imgTab, out TMP_Text teksTab)
    {
        var obj = BuatObjekUI(namaObjek, parent);
        var rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(lebar, 48f);

        imgTab = obj.AddComponent<Image>();
        imgTab.type = spriteTabCoklat != null && spriteTabCoklat.border != Vector4.zero
            ? Image.Type.Sliced : Image.Type.Simple;

        var btn = obj.AddComponent<Button>();
        btn.onClick.AddListener(() =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
            tabAktif = targetTab;
            if (scrollAreaGrid != null) scrollAreaGrid.verticalNormalizedPosition = 1f;
            PerbaruiTampilanTab();
            PerbaruiTampilan();
        });

        var objTeks = BuatObjekUI("Teks", obj.transform);
        var rtTeks = objTeks.GetComponent<RectTransform>();
        rtTeks.anchorMin = Vector2.zero;
        rtTeks.anchorMax = Vector2.one;
        rtTeks.offsetMin = new Vector2(8f, 2f);
        rtTeks.offsetMax = new Vector2(-8f, -2f);
        teksTab = TambahTMP(objTeks, label, 22f, new Color32(45, 30, 16, 255), TextAlignmentOptions.Center);
        teksTab.fontStyle = FontStyles.Bold;
    }

    void BangunKartuReferensi()
    {
        kartuReferensi.Clear();
        if (containerGrid == null) return;

        List<BahanData> sumber = new List<BahanData>();
        var bm = BahanManager.Instance != null ? BahanManager.Instance : FindAnyObjectByType<BahanManager>();
        if (bm != null && bm.semuaBahan.Count > 0)
        {
            sumber.AddRange(bm.semuaBahan);
        }
        else
        {
            foreach (var slot in daftarKartu)
            {
                if (slot != null && slot.bahan != null && !sumber.Contains(slot.bahan))
                    sumber.Add(slot.bahan);
            }
        }

        foreach (var bahan in sumber)
        {
            if (bahan == null) continue;

            var objKartu = BuatObjekUI("Kartu_" + bahan.id, containerGrid);
            var imgLatar = objKartu.AddComponent<Image>();
            imgLatar.sprite = spriteKartu;
            imgLatar.type = spriteKartu != null && spriteKartu.border != Vector4.zero
                ? Image.Type.Sliced : Image.Type.Simple;

            var btn = objKartu.AddComponent<Button>();
            BahanData targetBahan = bahan;
            btn.onClick.AddListener(() =>
            {
                if (GameManager.Instance == null || BahanManager.Instance == null) return;

                bool berhasil = BahanManager.Instance.SudahDibeli(targetBahan)
                    ? GameManager.Instance.RestockBahan(targetBahan)
                    : GameManager.Instance.BeliBahan(targetBahan);

                if (berhasil)
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
                    PerbaruiTampilan();
                }
            });

            // Nama di bagian atas kartu
            var objNama = BuatObjekUI("Nama", objKartu.transform);
            var rtNama = objNama.GetComponent<RectTransform>();
            rtNama.anchorMin = new Vector2(0f, 1f);
            rtNama.anchorMax = new Vector2(1f, 1f);
            rtNama.pivot = new Vector2(0.5f, 1f);
            rtNama.anchoredPosition = new Vector2(0f, -10f);
            rtNama.sizeDelta = new Vector2(-18f, 36f);
            var tmpNama = TambahTMP(objNama, bahan.id, 22f, new Color32(45, 28, 14, 255), TextAlignmentOptions.Center);
            tmpNama.fontStyle = FontStyles.Bold;
            tmpNama.enableAutoSizing = true;
            tmpNama.fontSizeMin = 14f;
            tmpNama.fontSizeMax = 22f;

            // Ikon bahan di tengah
            var objIkon = BuatObjekUI("Ikon", objKartu.transform);
            var rtIkon = objIkon.GetComponent<RectTransform>();
            rtIkon.anchorMin = new Vector2(0.5f, 0.5f);
            rtIkon.anchorMax = new Vector2(0.5f, 0.5f);
            rtIkon.pivot = new Vector2(0.5f, 0.5f);
            rtIkon.anchoredPosition = new Vector2(0f, 2f);
            rtIkon.sizeDelta = new Vector2(96f, 96f);
            var imgIkon = objIkon.AddComponent<Image>();
            imgIkon.sprite = bahan.ikon;
            imgIkon.preserveAspect = true;

            // Overlay Gembok (muncul saat terkunci)
            var objGembok = BuatObjekUI("Gembok", objKartu.transform);
            var rtGembok = objGembok.GetComponent<RectTransform>();
            rtGembok.anchorMin = new Vector2(0.5f, 0.5f);
            rtGembok.anchorMax = new Vector2(0.5f, 0.5f);
            rtGembok.pivot = new Vector2(0.5f, 0.5f);
            rtGembok.anchoredPosition = new Vector2(28f, -20f);
            rtGembok.sizeDelta = new Vector2(40f, 40f);
            var imgGembok = objGembok.AddComponent<Image>();
            imgGembok.sprite = spriteGembok;
            imgGembok.preserveAspect = true;
            imgGembok.raycastTarget = false;

            // Teks Level / Harga di bawah
            var objBawah = BuatObjekUI("Status", objKartu.transform);
            var rtBawah = objBawah.GetComponent<RectTransform>();
            rtBawah.anchorMin = new Vector2(0f, 0f);
            rtBawah.anchorMax = new Vector2(1f, 0f);
            rtBawah.pivot = new Vector2(0.5f, 0f);
            rtBawah.anchoredPosition = new Vector2(0f, 10f);
            rtBawah.sizeDelta = new Vector2(-16f, 36f);
            var tmpBawah = TambahTMP(objBawah, "Lv.1", 19f, new Color32(55, 36, 18, 255), TextAlignmentOptions.Center);
            tmpBawah.fontStyle = FontStyles.Bold;
            tmpBawah.enableAutoSizing = true;
            tmpBawah.fontSizeMin = 13f;
            tmpBawah.fontSizeMax = 19f;

            kartuReferensi.Add(new KartuReferensi
            {
                bahan = bahan,
                root = objKartu,
                latar = imgLatar,
                ikon = imgIkon,
                gembok = imgGembok,
                teksNama = tmpNama,
                teksBawah = tmpBawah,
                tombol = btn
            });
        }
    }

    void PerbaruiTampilanTab()
    {
        AturVisualTab(imgTabSemua, teksTabSemua, tabAktif == FilterTab.Semua);
        AturVisualTab(imgTabTerbuka, teksTabTerbuka, tabAktif == FilterTab.Terbuka);
        AturVisualTab(imgTabTerkunci, teksTabTerkunci, tabAktif == FilterTab.Terkunci);
    }

    void AturVisualTab(Image img, TMP_Text teks, bool aktif)
    {
        if (img != null)
        {
            img.sprite = aktif ? spriteTabCoklat : spriteTabHijau;
            img.color = aktif
                ? (spriteTabCoklat != null ? Color.white : new Color(0.60f, 0.45f, 0.30f, 1f))
                : (spriteTabHijau != null ? Color.white : new Color(0.62f, 0.74f, 0.44f, 1f));
        }

        if (teks != null)
            teks.color = aktif ? Color.white : new Color32(40, 30, 16, 255);
    }

    GameObject BuatObjekUI(string nama, Transform parent)
    {
        var go = new GameObject(nama, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = parent.gameObject.layer;
        return go;
    }

    TMP_Text TambahTMP(GameObject target, string teks, float ukuran, Color warna, TextAlignmentOptions align)
    {
        var tmp = target.AddComponent<TextMeshProUGUI>();
        if (fontUI != null) tmp.font = fontUI;
        tmp.text = teks;
        tmp.fontSize = ukuran;
        tmp.color = warna;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    // =====================================================================
    //  Mode Lama (Fallback) & Kontrol Buka/Tutup
    // =====================================================================
    void DaftarkanTombolKartu()
    {
        foreach (var slot in daftarKartu)
        {
            if (slot == null || slot.tombol == null || slot.bahan == null) continue;

            BahanData targetBahan = slot.bahan;
            slot.tombol.onClick.RemoveAllListeners();
            slot.tombol.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null && GameManager.Instance.BeliBahan(targetBahan))
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
                    PerbaruiTampilan();
                }
            });
        }
    }

    public void Buka()
    {
        if (panelTechTree == null) return;

        if (gunakanTampilanReferensi && !uiReferensiDibangun)
            BangunUIReferensi();

        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();

        panelTechTree.transform.SetAsLastSibling();
        panelTechTree.SetActive(true);
        Time.timeScale = 0f;
        PerbaruiTampilan();
    }

    public void Tutup()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        if (panelTechTree != null) panelTechTree.SetActive(false);

        bool bukuMasihBuka = BukuResep.Instance != null &&
                             BukuResep.Instance.panelBuku != null &&
                             BukuResep.Instance.panelBuku.activeSelf;
        var pause = FindAnyObjectByType<PauseManager>();
        bool pauseMasihBuka = pause != null && pause.panelPause != null && pause.panelPause.activeSelf;
        bool tugasMasihBuka = TugasUI.Instance != null && TugasUI.Instance.SedangTerbuka;
        Time.timeScale = (bukuMasihBuka || pauseMasihBuka || tugasMasihBuka) ? 0f : 1f;
    }

    void SegarkanJikaAktif()
    {
        if (panelTechTree != null && panelTechTree.activeSelf)
            PerbaruiTampilan();
    }

    public void PerbaruiTampilan()
    {
        if (BahanManager.Instance == null || GameManager.Instance == null)
            return;

        if (gunakanTampilanReferensi && uiReferensiDibangun)
        {
            PerbaruiTampilanReferensi();
            return;
        }

        int levelToko = GameManager.Instance.LevelSaatIni;
        int expToko = GameManager.Instance.ExpSaatIni;
        int expTarget = GameManager.Instance.ExpTargetLevelSaatIni;
        int uangToko = GameManager.Instance.UangSaatIni;

        if (teksInfoHeader != null)
        {
            string infoExp = levelToko >= GameManager.LEVEL_MAKS ? "MAX" : $"{expToko}/{expTarget} EXP";
            teksInfoHeader.text = $"Level {levelToko}/{GameManager.LEVEL_MAKS} ({infoExp})   |   Uang: Rp {uangToko:N0}";
        }

        // Perbarui header tiap tier
        foreach (var tier in daftarTier)
        {
            if (tier == null) continue;
            bool tierTerbuka = levelToko >= tier.levelMinimum;

            if (tier.bgHeader != null)
            {
                tier.bgHeader.color = tierTerbuka
                    ? new Color(0.84f, 0.74f, 0.58f, 1f)
                    : new Color(0.68f, 0.65f, 0.60f, 1f);
            }

            if (tier.teksJudul != null)
            {
                tier.teksJudul.text = tier.levelMinimum == 0
                    ? "TIER 0 — Bahan Dasar (Gratis)"
                    : (tierTerbuka
                        ? $"TIER {tier.nomorTier} — Level {tier.levelMinimum} (Terbuka)"
                        : $"TIER {tier.nomorTier} — Terkunci (Butuh Level {tier.levelMinimum})");
            }
        }

        // Perbarui tampilan & interaksi tiap kartu bahan
        foreach (var slot in daftarKartu)
        {
            if (slot == null || slot.bahan == null) continue;

            BahanData bahan = slot.bahan;
            bool tierTerbuka = levelToko >= bahan.levelMinimum;
            bool sudahDibeli = BahanManager.Instance.SudahDibeli(bahan);
            bool bisaBeli = BahanManager.Instance.BisaDibeli(bahan, levelToko, uangToko);

            if (slot.latarKartu != null)
            {
                if (sudahDibeli)
                    slot.latarKartu.color = new Color(0.80f, 0.93f, 0.80f, 1f);
                else if (!tierTerbuka)
                    slot.latarKartu.color = new Color(0.76f, 0.74f, 0.72f, 1f);
                else if (bisaBeli)
                    slot.latarKartu.color = new Color(1f, 0.98f, 0.90f, 1f);
                else
                    slot.latarKartu.color = new Color(0.95f, 0.87f, 0.84f, 1f);
            }

            if (slot.ikon != null)
            {
                slot.ikon.sprite = bahan.ikon;
                slot.ikon.color = tierTerbuka ? Color.white : new Color(0.15f, 0.15f, 0.15f, 0.55f);
            }

            if (slot.teksNama != null)
            {
                slot.teksNama.text = tierTerbuka
                    ? CultureInfo.CurrentCulture.TextInfo.ToTitleCase(bahan.id.Replace('_', ' '))
                    : "???";
            }

            if (slot.teksStatus != null)
            {
                if (sudahDibeli)
                {
                    slot.teksStatus.text = "Dimiliki";
                    slot.teksStatus.color = new Color(0.15f, 0.55f, 0.22f, 1f);
                }
                else if (!tierTerbuka)
                {
                    slot.teksStatus.text = $"Terkunci (Lv.{bahan.levelMinimum})";
                    slot.teksStatus.color = new Color(0.35f, 0.35f, 0.35f, 1f);
                }
                else if (bisaBeli)
                {
                    slot.teksStatus.text = $"Beli Rp {bahan.hargaBeli:N0}";
                    slot.teksStatus.color = new Color(0.10f, 0.45f, 0.72f, 1f);
                }
                else
                {
                    slot.teksStatus.text = $"Rp {bahan.hargaBeli:N0} (Uang kurang)";
                    slot.teksStatus.color = new Color(0.75f, 0.20f, 0.20f, 1f);
                }
            }

            if (slot.tombol != null)
                slot.tombol.interactable = tierTerbuka && !sudahDibeli && bisaBeli;
        }
    }

    void PerbaruiTampilanReferensi()
    {
        int levelToko = GameManager.Instance.LevelSaatIni;
        int expToko = GameManager.Instance.ExpSaatIni;
        int expTarget = GameManager.Instance.ExpTargetLevelSaatIni;
        int uangToko = GameManager.Instance.UangSaatIni;

        if (imgExpFill != null)
        {
            imgExpFill.fillAmount = levelToko >= GameManager.LEVEL_MAKS
                ? 1f
                : Mathf.Clamp01(expTarget > 0 ? (float)expToko / expTarget : 0f);
        }

        if (teksExpBar != null)
        {
            string infoExp = levelToko >= GameManager.LEVEL_MAKS ? "MAX" : $"{expToko}/{expTarget}";
            teksExpBar.text = $"EXP  Lv.{levelToko} ({infoExp})";
        }

        if (teksUangPill != null)
            teksUangPill.text = $"Uang: Rp {uangToko:N0}";

        // Hitung jumlah per kategori untuk label tab
        int totalSemua = 0, totalTerbuka = 0, totalTerkunci = 0;
        foreach (var k in kartuReferensi)
        {
            if (k == null || k.bahan == null) continue;
            totalSemua++;
            if (BahanManager.Instance.SudahDibeli(k.bahan)) totalTerbuka++;
            else totalTerkunci++;
        }
        if (teksTabSemua != null) teksTabSemua.text = $"Semua ({totalSemua})";
        if (teksTabTerbuka != null) teksTabTerbuka.text = $"Terbuka ({totalTerbuka})";
        if (teksTabTerkunci != null) teksTabTerkunci.text = $"Terkunci ({totalTerkunci})";

        foreach (var k in kartuReferensi)
        {
            if (k == null || k.bahan == null) continue;

            BahanData b = k.bahan;
            bool tierTerbuka = levelToko >= b.levelMinimum;
            bool sudahDibeli = BahanManager.Instance.SudahDibeli(b);
            bool bisaBeli = BahanManager.Instance.BisaDibeli(b, levelToko, uangToko);
            int stok = sudahDibeli ? BahanManager.Instance.AmbilStok(b) : 0;
            int stokMaks = Mathf.Max(1, b.stokMaks);
            bool bisaRestock = sudahDibeli && stok < stokMaks &&
                               (uangToko >= b.HargaRestockEfektif ||
                                (stok <= 0 && BahanManager.Instance.AmbilResepAdaStok(GameManager.Instance.semuaResep).Count == 0));

            bool tampil = tabAktif == FilterTab.Semua
                || (tabAktif == FilterTab.Terbuka && sudahDibeli)
                || (tabAktif == FilterTab.Terkunci && !sudahDibeli);

            k.root.SetActive(tampil);
            if (!tampil) continue;

            int levelTampil = Mathf.Max(1, b.levelMinimum);

            if (k.latar != null)
            {
                if (sudahDibeli)
                {
                    k.latar.sprite = spriteKartu;
                    k.latar.color = stok <= 0
                        ? new Color(1f, 0.84f, 0.82f, 1f)
                        : (spriteKartu != null ? Color.white : new Color(0.95f, 0.91f, 0.83f, 1f));
                }
                else if (!tierTerbuka)
                {
                    k.latar.sprite = spriteKartuTerkunci != null ? spriteKartuTerkunci : spriteKartu;
                    k.latar.color = spriteKartuTerkunci != null ? Color.white : new Color(0.56f, 0.50f, 0.43f, 1f);
                }
                else if (bisaBeli)
                {
                    k.latar.sprite = spriteKartu;
                    k.latar.color = new Color(1f, 0.98f, 0.88f, 1f);
                }
                else
                {
                    k.latar.sprite = spriteKartu;
                    k.latar.color = new Color(0.90f, 0.84f, 0.78f, 1f);
                }
            }

            if (k.ikon != null)
            {
                k.ikon.sprite = b.ikon;
                k.ikon.color = tierTerbuka
                    ? (sudahDibeli ? (stok <= 0 ? new Color(1f, 0.7f, 0.7f, 0.85f) : Color.white) : new Color(1f, 1f, 1f, 0.85f))
                    : new Color(0.12f, 0.10f, 0.08f, 0.85f);
            }

            if (k.gembok != null)
                k.gembok.gameObject.SetActive(!tierTerbuka && spriteGembok != null);

            if (k.teksNama != null)
            {
                k.teksNama.text = tierTerbuka
                    ? CultureInfo.CurrentCulture.TextInfo.ToTitleCase(b.id.Replace('_', ' '))
                    : "???";
                k.teksNama.color = tierTerbuka
                    ? new Color32(45, 28, 14, 255)
                    : new Color32(30, 22, 16, 255);
            }

            if (k.teksBawah != null)
            {
                if (sudahDibeli)
                {
                    if (stok <= 0)
                    {
                        bool daruratGratis = uangToko < b.HargaRestockEfektif && bisaRestock;
                        k.teksBawah.text = daruratGratis
                            ? "HABIS! Gratis +5"
                            : $"HABIS! +{b.jumlahPerRestock} (Rp {b.HargaRestockEfektif:N0})";
                        k.teksBawah.color = new Color32(180, 35, 35, 255);
                    }
                    else if (stok < stokMaks && uangToko >= b.HargaRestockEfektif)
                    {
                        k.teksBawah.text = $"Stok: {stok} • +{b.jumlahPerRestock} (Rp {b.HargaRestockEfektif:N0})";
                        k.teksBawah.color = stok <= 2
                            ? new Color32(190, 95, 15, 255)
                            : new Color32(35, 110, 45, 255);
                    }
                    else
                    {
                        k.teksBawah.text = stok >= stokMaks ? $"Stok: {stok} (Penuh)" : $"Stok: {stok}";
                        k.teksBawah.color = new Color32(55, 36, 18, 255);
                    }
                }
                else if (!tierTerbuka)
                {
                    k.teksBawah.text = $"Lv.{b.levelMinimum}";
                    k.teksBawah.color = new Color32(30, 22, 16, 255);
                }
                else if (bisaBeli)
                {
                    k.teksBawah.text = $"Lv.{levelTampil} • Rp {b.hargaBeli:N0}";
                    k.teksBawah.color = new Color32(20, 105, 165, 255);
                }
                else
                {
                    k.teksBawah.text = $"Lv.{levelTampil} • Rp {b.hargaBeli:N0}";
                    k.teksBawah.color = new Color32(175, 45, 45, 255);
                }
            }

            if (k.tombol != null)
                k.tombol.interactable = (tierTerbuka && !sudahDibeli && bisaBeli) || bisaRestock;
        }
    }

    /// <summary>
    /// Preview tampilan kartu di Edit Mode (saat belum masuk Play Mode).
    /// </summary>
    void PerbaruiTampilanPreviewEditor()
    {
        if (imgExpFill != null) imgExpFill.fillAmount = 0.65f;
        if (teksExpBar != null) teksExpBar.text = "EXP  Lv.1 (0/100)";
        if (teksUangPill != null) teksUangPill.text = "Uang: Rp 0";

        // Hitung jumlah per kategori untuk label tab
        int totalSemua = 0, totalTerbuka = 0, totalTerkunci = 0;
        foreach (var k in kartuReferensi)
        {
            if (k == null || k.bahan == null) continue;
            totalSemua++;
            if (k.bahan.tersediaDiAwal) totalTerbuka++;
            else totalTerkunci++;
        }
        if (teksTabSemua != null) teksTabSemua.text = $"Semua ({totalSemua})";
        if (teksTabTerbuka != null) teksTabTerbuka.text = $"Terbuka ({totalTerbuka})";
        if (teksTabTerkunci != null) teksTabTerkunci.text = $"Terkunci ({totalTerkunci})";

        foreach (var k in kartuReferensi)
        {
            if (k == null || k.bahan == null) continue;
            bool terbuka = k.bahan.tersediaDiAwal;
            int lvl = Mathf.Max(1, k.bahan.levelMinimum);

            if (k.latar != null)
            {
                k.latar.sprite = terbuka ? spriteKartu : (spriteKartuTerkunci != null ? spriteKartuTerkunci : spriteKartu);
                k.latar.color = Color.white;
            }
            if (k.ikon != null)
            {
                k.ikon.sprite = k.bahan.ikon;
                k.ikon.color = terbuka ? Color.white : new Color(0.12f, 0.10f, 0.08f, 0.85f);
            }
            if (k.gembok != null)
                k.gembok.gameObject.SetActive(!terbuka && spriteGembok != null);
            if (k.teksNama != null)
            {
                k.teksNama.text = terbuka
                    ? CultureInfo.CurrentCulture.TextInfo.ToTitleCase(k.bahan.id.Replace('_', ' '))
                    : "???";
                k.teksNama.color = terbuka
                    ? new Color32(52, 30, 12, 255)
                    : new Color32(34, 22, 12, 255);
            }
            if (k.teksBawah != null)
            {
                k.teksBawah.text = $"Lv.{lvl}";
                k.teksBawah.color = terbuka
                    ? new Color32(52, 30, 12, 255)
                    : new Color32(34, 22, 12, 255);
            }
        }
    }
}
