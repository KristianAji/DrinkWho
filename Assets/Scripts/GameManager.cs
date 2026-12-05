using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Mengatur seluruh alur game: pelanggan -> dapur -> sajikan -> grade,
/// ditambah sistem hari, target harian, rekap, kondisi menang/kalah, dan save/resume.
/// Penilaian: AKURASI (sesuai pesanan) menentukan bayaran, reputasi, target, dan bintang Buku Resep;
/// GRADE A-E menentukan tingkat KESEHATAN isi gelas (lihat GradeCalculator) dan memengaruhi bar kesehatan.
/// Mendukung mode Single-Scene maupun Multi-Scene (Kasir, Dapur, Rekap).
/// Pasang di objek kosong "GameManager" (di luar Canvas, jangan pernah dinonaktifkan).
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    enum AksiLanjut { HariBerikutnya, MainLagi }

    [Header("Multi-Scene (Scene Terpisah)")]
    [Tooltip("Jika dicentang atau panelDapur kosong, dapur akan dimuat dari scene terpisah (Additive).")]
    public bool gunakanMultiScene = true;
    public string namaSceneDapur = "Dapur";
    public string namaSceneRekap = "Rekap";

    [Header("Data")]
    public List<ResepData> semuaResep = new List<ResepData>();

    [Header("Panel")]
    public GameObject panelKasir;
    public GameObject panelDapur;
    public GameObject panelRekap;
    [Tooltip("Panel HUD kasir (bar kesehatan, reputasi, info hari). Disembunyikan saat di dapur.")]
    public GameObject panelHUD;

    [Header("UI Teks - Permainan")]
    public TMP_Text teksHint;
    public TMP_Text teksDaftarBahan;
    public TMP_Text teksHasil;
    public TMP_Text teksHari;     // contoh: "Hari 1/7"
    public TMP_Text teksTarget;   // contoh: "Target: 1/3" + "Pelanggan: 2/5"
    [Tooltip("Teks saldo uang kas yang tampil di HUD kasir.")]
    public TMP_Text teksUangKasir; // contoh: "Rp 15.000"
    [Tooltip("Teks level toko di HUD kasir (opsional).")]
    public TMP_Text teksLevel;

    [Header("UI - Notifikasi Level & Tech Tree")]
    public GameObject panelNotifLevel;
    public TMP_Text teksNotifLevel;
    public Image imgNotifLevel;
    public Sprite spriteNotifBiasa;
    public Sprite spriteNotifBahanBaru;
    public GameObject badgeTechTree;

    [Header("UI - Kartu Hasil Grade")]
    [Tooltip("Kartu (PanelHasil) yang membungkus TeksHasil. Muncul saat ada hasil, hilang saat kosong.")]
    public GameObject panelHasil;
    [Tooltip("Kotak hint pelanggan (PanelDialog). Disembunyikan sebentar saat kartu hasil muncul.")]
    public GameObject panelDialog;

    [Header("UI - Gelas Hasil")]
    [Tooltip("Image (GelasMinuman) di meja kasir yang menampilkan minuman hasil racikan.")]
    public Image gambarGelas;
    [Tooltip("Skor kemiripan minimal agar gelas muncul. Di bawah ini = campuran gagal, tanpa gelas.")]
    public float skorMinimalGelas = 40f;

    [Header("UI - Karakter Pelanggan")]
    [Tooltip("Komponen Image pada objek Pelanggan di kasir.")]
    public Image gambarPelanggan;
    [Tooltip("Daftar variasi karakter pelanggan (anak sekolah, karyawan, mahasiswa, ibu, dsb).")]
    public Sprite[] variasiPelanggan;
    [Tooltip("Sprite khusus petugas dinkes (hanya muncul di hari terakhir).")]
    public Sprite spritePetugasDinkes;

    [Header("UI - Dapur")]
    [Tooltip("Teks hint pelanggan yang tampil di dapur (gelembung bicara atas), supaya pemain tidak lupa pesanan.")]
    public TMP_Text teksHintDapur;
    [Tooltip("Gambar ikon di tiap slot papan catatan. Jumlah elemen = batas maksimal bahan per racikan.")]
    public Image[] ikonSlot;

    [Header("UI Teks - Rekap")]
    public TMP_Text teksJudulRekap;
    public TMP_Text teksIsiRekap;
    public TMP_Text teksTombolLanjut;

    [Header("UI Bar")]
    public Slider barTimer;
    public Slider barKesehatan;
    public Slider barReputasi;

    [Header("UI Bar Pelanggan (NPC)")]
    [Tooltip("Bar kepuasan pelanggan yang sedang dilayani (0 - 100%)")]
    public Slider barKepuasanNPC;
    [Tooltip("Bar kesehatan pelanggan yang sedang dilayani (0 - 100%)")]
    public Slider barKesehatanNPC;

    [Header("Pengaturan Hari")]
    [Tooltip("Jumlah pelanggan yang harus dilayani dengan racikan BERHASIL (sesuai pesanan, skor akurasi >= 50) per hari. Panjang array = jumlah hari.")]
    public int[] targetPelanggan = { 3, 4, 5, 5, 6, 7, 8 };
    [Tooltip("Tingkat hint tiap hari: 1 = mudah, 2 = sedang, 3 = sulit.")]
    public int[] tingkatHintPerHari = { 1, 1, 2, 2, 2, 3, 3 };
    public float waktuMaks = 30f;
    public float jedaPelangganBaru = 2f;

    [Header("Bar Toko")]
    public float kesehatanAwal = 50f;
    public float reputasiAwal = 50f;
    [Tooltip("Pengali efek ke bar. Pakai 5 untuk uji supaya perubahan terlihat, 1 untuk nilai asli proposal.")]
    public float pengaliEfekBar = 1f;

    [Header("Menang / Kalah")]
    public float reputasiMenang = 60f;
    public float kesehatanMenang = 55f;
    public int maxHariGagalBerturut = 3;
    [Tooltip("Jika dicentang, permainan berjalan tanpa batas hari (tetap bisa kalah jika reputasi/kesehatan 0 atau gagal target 3x).")]
    public bool modeEndless = true;

    [Header("Bintang Toko & Menang (5 Bintang)")]
    [Tooltip("Nilai minimal Kesehatan & Reputasi toko agar mencapai 5 bintang penuh dan memicu kondisi menang.")]
    public float batasMenangBintang5 = 75f;
    public Sprite spriteBintangPenuh;
    public Sprite spriteBintangKosong;
    public Image[] ikonBintangToko;

    [Header("Upgrade Kedai")]
    [Tooltip("Apakah pemain sudah membeli upgrade timer ekstra +5 detik?")]
    public bool punyaUpgradeTimer = false;

    [Header("Sistem Waktu Harian (Siang - Malam)")]
    [Tooltip("Durasi 1 hari operasional dalam detik waktu nyata (contoh: 120 = 2 menit).")]
    public float durasiHariDetik = 120f; // 120 detik = 2 menit (setiap 10 detik = 1 jam game)
    [Tooltip("Teks jam operasional di HUD kasir (contoh: 09.30 Pagi atau 19.15 Malam).")]
    public TMP_Text teksJam;
    [Tooltip("Image background kasir (BgKasir).")]
    public Image gambarBgKasir;
    [Tooltip("Sprite kasir siang (kasir.png).")]
    public Sprite spriteBgSiang;
    [Tooltip("Sprite kasir malam (kasir_malam.png).")]
    public Sprite spriteBgMalam;
    public int jamBuka = 9;   // 09:00
    public int jamTutup = 21; // 21:00

    // Timer internal waktu hari
    private float timerHariBerjalan;
    private bool hariSedangBerjalan;

    // ---------- State ----------
    ResepData resepAktif;
    readonly List<BahanData> dipilih = new List<BahanData>();
    float sisaWaktu;
    bool pelangganMenunggu;
    bool sedangMemprosesPesanan; // Pengaman anti spam-click tombol Terima / Tolak Pesanan
    float kesehatan;
    float reputasi;

    // State status internal NPC aktif
    private float kepuasanNPC;  // Nilai 0 - 100
    private float kesehatanNPC; // Nilai 0 - 100

    int hariKe;
    int targetHariIni;
    int sudahDatang;
    int baikHariIni;
    int tingkatHint = 1;
    readonly int[] jumlahGrade = new int[5]; // A, B, C, D, E
    int ditolakHariIni;
    int habisWaktuHariIni;
    int hariGagalBerturut;
    int exp;
    int uang;
    int uangDidapatHariIni;
    int totalMinumanTerjual;

    public const int LEVEL_MAKS = 50;
    int level = 1;
    int expDidapatHariIni;

    AksiLanjut aksiLanjut;
    int indeksPelangganSebelumnya = -1;

    DapurUI dapurUI;
    RekapUI rekapUI;
    bool dapurSceneAktif;
    AsyncOperation dapurLoadOp;   // Untuk menunda unload bila scene Dapur belum selesai dimuat
    bool sedangDiRekap;           // True selama layar rekap tampil (syarat beli upgrade)
    bool dinkesSudahDatang;       // Petugas Dinkes hanya muncul SEKALI di hari terakhir
    bool sudahMenangEndless;      // True setelah mencapai 5 bintang di mode endless
    // Data rekap terakhir, dipakai untuk menyegarkan teks rekap setelah beli upgrade
    string rekapAwalan = "";
    string rekapStatus = "";
    int rekapExp;
    int rekapUang;
    string ringkasanTerakhir = "";
    bool rekapSceneAktif;
    string pendingJudulRekap;
    string pendingIsiRekap;
    string pendingTombolRekap;

    int JumlahHari { get { return targetPelanggan.Length; } }
    public int HariSaatIni => hariKe;
    public int UangSaatIni => uang;
    public int LevelSaatIni => level;
    public int ExpSaatIni => exp;
    public bool SedangDiRekap => sedangDiRekap;
    public float ProgresTimerPelanggan
    {
        get
        {
            float total = punyaUpgradeTimer ? (waktuMaks + 5f) : waktuMaks;
            return total > 0f ? Mathf.Clamp01(sisaWaktu / total) : 0f;
        }
    }
    public float SisaWaktuPelanggan => sisaWaktu;
    public bool AdaPelangganMenunggu => pelangganMenunggu;
    public Sprite SpritePelangganAktif => gambarPelanggan != null ? gambarPelanggan.sprite : null;
    public bool ApakahBahanDipilih(BahanData b) => b != null && dipilih.Contains(b);

    public int ExpUntukLevelBerikutnya(int lvl)
    {
        if (lvl <= 10) return 100;
        if (lvl <= 20) return 200;
        if (lvl <= 30) return 350;
        if (lvl <= 40) return 500;
        return 750;
    }

    public int ExpTargetLevelSaatIni => ExpUntukLevelBerikutnya(level);

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f; // Menjamin game selalu berjalan normal setiap kali scene dimulai

        if (GetComponent<TugasManager>() == null) gameObject.AddComponent<TugasManager>();

        if (panelHUD == null)
        {
            var h = GameObject.Find("HUD");
            if (h != null) panelHUD = h;
        }

        if (gambarPelanggan == null)
        {
            var p = GameObject.Find("Pelanggan");
            if (p != null) gambarPelanggan = p.GetComponent<Image>();
        }

        if (teksUangKasir == null)
        {
            var u = GameObject.Find("TeksUangKasir") ?? GameObject.Find("TeksUang");
            if (u != null) teksUangKasir = u.GetComponent<TMP_Text>();
        }

        if (gambarBgKasir == null)
        {
            var bg = GameObject.Find("BgKasir");
            if (bg != null) gambarBgKasir = bg.GetComponent<Image>();
        }

        if (teksJam == null)
        {
            var tj = GameObject.Find("TeksJam") ?? GameObject.Find("TeksWaktu");
            if (tj != null) teksJam = tj.GetComponent<TMP_Text>();
        }

#if UNITY_EDITOR
        if (spriteBgSiang == null)
            spriteBgSiang = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset-Game/Latar/kasir.png");
        if (spriteBgMalam == null)
            spriteBgMalam = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset-Game/Latar/kasir_malam.png");
#endif

#if UNITY_EDITOR
        if (variasiPelanggan == null || variasiPelanggan.Length == 0)
        {
            MuatVariasiPelangganOtomatis();
        }
#endif
    }

    void SetHUD(bool aktif)
    {
        if (panelHUD == null)
        {
            var h = GameObject.Find("HUD");
            if (h != null) panelHUD = h;
        }
        if (panelHUD != null) panelHUD.SetActive(aktif);
    }

    // =====================================================================
    //  Mulai
    // =====================================================================
    void Start()
    {
        Time.timeScale = 1f; // Menjamin game selalu berjalan normal setiap kali scene dimulai

        if (targetPelanggan == null || targetPelanggan.Length == 0)
        {
            Debug.LogError("GameManager: Target Pelanggan masih kosong!");
            return;
        }

        if (panelRekap == null && string.IsNullOrEmpty(namaSceneRekap))
        {
            Debug.LogWarning("GameManager: Panel Rekap belum dihubungkan dan namaSceneRekap kosong.");
        }

        // Resume dari menu utama -> muat save, selain itu mulai baru
        DataSimpan data;
        if (SaveSystem.LanjutDariSave && SaveSystem.Muat(out data))
            LanjutGame(data);
        else
            MulaiGameBaru();

        SaveSystem.LanjutDariSave = false;
    }

    public void MulaiGameBaru()
    {
        Time.timeScale = 1f;
        CancelInvoke();

        kesehatan = kesehatanAwal;
        reputasi = reputasiAwal;
        hariKe = 1;
        hariGagalBerturut = 0;
        level = 1;
        exp = 0;
        uang = 0;
        totalMinumanTerjual = 0;
        punyaUpgradeTimer = false;
        sudahMenangEndless = false;

        if (BahanManager.Instance != null)
            BahanManager.Instance.ResetKeAwal();

        if (TugasManager.Instance != null)
            TugasManager.Instance.ResetKeAwal();

        UpdateBar();

        if (panelRekap != null) panelRekap.SetActive(false);
        if (panelNotifLevel != null) panelNotifLevel.SetActive(false);
        MulaiHari();
    }

    // Melanjutkan dari checkpoint awal hari terakhir
    void LanjutGame(DataSimpan d)
    {
        Time.timeScale = 1f;
        CancelInvoke();

        hariKe = modeEndless ? Mathf.Max(1, d.hariKe) : Mathf.Clamp(d.hariKe, 1, JumlahHari);
        kesehatan = d.kesehatan;
        reputasi = d.reputasi;
        hariGagalBerturut = d.hariGagalBerturut;
        level = Mathf.Clamp(d.level, 1, LEVEL_MAKS);
        exp = Mathf.Max(0, d.exp);
        uang = d.uang;
        punyaUpgradeTimer = d.upgradeTimer;
        sudahMenangEndless = d.sudahMenangEndless;

        if (BahanManager.Instance != null)
            BahanManager.Instance.MuatDariSave(d.bahanDibeli, d.stokBahan);

        if (TugasManager.Instance != null)
            TugasManager.Instance.MuatDariSave(d);

        UpdateBar();

        if (panelRekap != null) panelRekap.SetActive(false);
        if (panelNotifLevel != null) panelNotifLevel.SetActive(false);
        MulaiHari();
    }

    // Checkpoint: dipanggil di awal tiap hari.
    // Catatan: bintang Buku Resep disimpan sendiri oleh KemajuanResep (PlayerPrefs).
    void SimpanProgres()
    {
        var data = new DataSimpan
        {
            hariKe = hariKe,
            kesehatan = kesehatan,
            reputasi = reputasi,
            hariGagalBerturut = hariGagalBerturut,
            level = level,
            exp = exp,
            uang = uang,
            resepTerbuka = KemajuanResep.HitungResepTerbuka(semuaResep, SaveSystem.SlotAktif),
            upgradeTimer = punyaUpgradeTimer,
            bahanDibeli = BahanManager.Instance != null
                ? BahanManager.Instance.EksporUntukSave()
                : new System.Collections.Generic.List<string>(),
            stokBahan = BahanManager.Instance != null
                ? BahanManager.Instance.EksporStokUntukSave()
                : new System.Collections.Generic.List<EntriStokBahan>(),
            sudahMenangEndless = sudahMenangEndless
        };
        if (TugasManager.Instance != null)
            TugasManager.Instance.EksporKeSave(data);
        SaveSystem.Simpan(data);
    }

    void MulaiHari()
    {
        if (TugasManager.Instance != null)
            TugasManager.Instance.MulaiHariBaru(hariKe);

        SimpanProgres();

        int idx = Mathf.Clamp(hariKe - 1, 0, targetPelanggan.Length - 1);
        targetHariIni = targetPelanggan[idx];

        // Reset timer harian realtime
        timerHariBerjalan = 0f;
        hariSedangBerjalan = true;

        tingkatHint = 1;
        if (tingkatHintPerHari != null && tingkatHintPerHari.Length > 0)
            tingkatHint = tingkatHintPerHari[Mathf.Clamp(hariKe - 1, 0, tingkatHintPerHari.Length - 1)];

        sedangDiRekap = false;
        dinkesSudahDatang = false;
        sudahDatang = 0;
        baikHariIni = 0;
        ditolakHariIni = 0;
        habisWaktuHariIni = 0;
        uangDidapatHariIni = 0;
        expDidapatHariIni = 0;
        System.Array.Clear(jumlahGrade, 0, jumlahGrade.Length);

        UpdateWaktuHarian(); // Set ke 09.00 Pagi
        PelangganBaru();
    }

    void Update()
    {
        // 1. Timer Jam Realtime Kedai (Berjalan terus selama hari aktif)
        if (hariSedangBerjalan)
        {
            timerHariBerjalan += Time.deltaTime;
            UpdateWaktuHarian();

            // Jika waktu sudah mencapai batas durasi (Jam 21.00 / Toko Tutup)
            if (timerHariBerjalan >= durasiHariDetik)
            {
                hariSedangBerjalan = false;
                // Jika kartu hasil pelanggan terakhir sedang tampil atau pemain sedang meracik di Dapur,
                // tunggu selesai dulu sebelum menutup hari secara otomatis.
                if (!IsInvoking(nameof(LanjutSetelahPelanggan)) && !sedangMemprosesPesanan)
                {
                    AkhiriHari();
                }
                return;
            }
        }

        // 2. Timer Pelanggan yang sedang menunggu pesanan
        if (!pelangganMenunggu) return;

        sisaWaktu -= Time.deltaTime;
        float totalWaktu = punyaUpgradeTimer ? (waktuMaks + 5f) : waktuMaks;

        if (barTimer != null) barTimer.value = Mathf.Clamp01(sisaWaktu / totalWaktu);

        if (barKepuasanNPC != null)
        {
            kepuasanNPC = Mathf.Clamp((sisaWaktu / totalWaktu) * 100f, 0f, 100f);
            barKepuasanNPC.value = kepuasanNPC / 100f;
        }

        if (sisaWaktu <= 0f)
            Selesai('E', true);
    }

    // =====================================================================
    //  Alur pelanggan
    // =====================================================================
    void PelangganBaru()
    {
        if (semuaResep == null || semuaResep.Count == 0)
        {
            Debug.LogError("GameManager: daftar Semua Resep masih kosong!");
            return;
        }

        sudahDatang++;

        // Set nilai awal NPC sesuai proposal
        kepuasanNPC = 100f; // Pelanggan datang dengan kepuasan penuh
        kesehatanNPC = Random.Range(40f, 60f); // Pelanggan datang dengan kondisi kesehatan awal sedang
        UpdateBarNPC();

        // Acak variasi visual karakter pelanggan
        GantiVisualPelanggan();

        resepAktif = PilihResepBaru();
        string hint = resepAktif.AmbilHint(tingkatHint);
        if (teksHint != null) teksHint.text = hint;
        if (teksHintDapur != null) teksHintDapur.text = hint;

        dipilih.Clear();
        UpdateDaftar();

        sisaWaktu = punyaUpgradeTimer ? (waktuMaks + 5f) : waktuMaks;
        if (barTimer != null) barTimer.value = 1f;
        pelangganMenunggu = true;
        sedangMemprosesPesanan = false;

        if (panelKasir != null) panelKasir.SetActive(true);
        if (panelDapur != null) panelDapur.SetActive(false);
        SetHUD(true);
        TampilkanHasil("");

        UpdateHUD();
    }

    // Pilih resep acak yang bahannya sudah dimiliki dan ada stoknya, hindari resep yang sama persis dengan pelanggan sebelumnya
    ResepData PilihResepBaru()
    {
        List<ResepData> kandidat = null;
        if (BahanManager.Instance != null)
        {
            kandidat = BahanManager.Instance.AmbilResepAdaStok(semuaResep);
            if (kandidat == null || kandidat.Count == 0)
                kandidat = BahanManager.Instance.AmbilResepTersedia(semuaResep);
        }
        else
        {
            kandidat = semuaResep;
        }

        if (kandidat == null || kandidat.Count == 0)
            kandidat = semuaResep;

        ResepData pilihan = null;
        for (int i = 0; i < 10; i++)
        {
            pilihan = kandidat[Random.Range(0, kandidat.Count)];
            if (pilihan != null && (kandidat.Count == 1 || pilihan != resepAktif)) break;
        }
        if (pilihan == null) pilihan = kandidat.Find(r => r != null);
        return pilihan;
    }

    void TambahExp(int jumlah)
    {
        if (jumlah <= 0 || level >= LEVEL_MAKS) return;

        bool adaNaikLevel = false;
        bool adaBahanBaru = false;

        exp += jumlah;
        while (level < LEVEL_MAKS)
        {
            int butuh = ExpUntukLevelBerikutnya(level);
            if (exp < butuh) break;

            exp -= butuh;
            level++;
            adaNaikLevel = true;

            if (BahanManager.Instance != null && BahanManager.Instance.AdaBahanDiLevel(level))
                adaBahanBaru = true;
        }

        if (level >= LEVEL_MAKS)
            exp = 0;

        if (adaNaikLevel)
            TampilkanNotifLevel(adaBahanBaru);
    }

    void TampilkanNotifLevel(bool adaBahanBaru)
    {
        if (panelNotifLevel == null) return;

        if (imgNotifLevel != null)
        {
            Sprite targetSprite = (adaBahanBaru && spriteNotifBahanBaru != null)
                ? spriteNotifBahanBaru
                : spriteNotifBiasa;

            if (targetSprite != null)
            {
                imgNotifLevel.sprite = targetSprite;
                imgNotifLevel.color = Color.white;
            }
        }

        if (teksNotifLevel != null)
        {
            teksNotifLevel.text = adaBahanBaru
                ? $"<b>Level {level}!</b> Bahan baru tersedia di menu Bahan!"
                : $"Naik ke <b>Level {level}</b>!";
        }

        panelNotifLevel.SetActive(true);
        CancelInvoke(nameof(SembunyikanNotifLevel));
        Invoke(nameof(SembunyikanNotifLevel), adaBahanBaru ? 4f : 2.5f);
    }

    void SembunyikanNotifLevel()
    {
        if (panelNotifLevel != null)
            panelNotifLevel.SetActive(false);
    }

    // Tombol "Terima Pesanan"
    public void TerimaPesanan()
    {
        if (!pelangganMenunggu || sedangMemprosesPesanan) return;

        // Jika bahan pesanan ada yang habis, ingatkan pemain untuk restock dulu di menu Bahan (mencegah terjebak di Dapur)
        if (BahanManager.Instance != null && resepAktif != null && !BahanManager.Instance.ApakahResepAdaStok(resepAktif))
        {
            var habis = new List<string>();
            if (resepAktif.bahanWajib != null)
            {
                foreach (var b in resepAktif.bahanWajib)
                {
                    if (b != null && !BahanManager.Instance.AdaStok(b))
                    {
                        string n = b.id.Replace('_', ' ');
                        if (!habis.Contains(n)) habis.Add(n);
                    }
                }
            }
            if (habis.Count > 0)
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
                TampilkanNotifStok(habis, null);
                return;
            }
        }

        sedangMemprosesPesanan = true;

        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        if (panelKasir != null) panelKasir.SetActive(false);
        SetHUD(false);

        if (panelDapur != null)
        {
            panelDapur.SetActive(true);
        }
        else if (gunakanMultiScene && !string.IsNullOrEmpty(namaSceneDapur))
        {
            if (!dapurSceneAktif)
            {
                dapurSceneAktif = true;
                dapurLoadOp = SceneManager.LoadSceneAsync(namaSceneDapur, LoadSceneMode.Additive);
            }
        }
    }

    // Tombol "Tolak Pesanan"
    public void TolakPesanan()
    {
        if (!pelangganMenunggu || sedangMemprosesPesanan) return;
        sedangMemprosesPesanan = true;
        pelangganMenunggu = false;

        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();

        ditolakHariIni++;
        reputasi -= 0.5f * pengaliEfekBar;
        UpdateBar();

        TampilkanHasil("<b>Pesanan ditolak</b>");
        Invoke(nameof(LanjutSetelahPelanggan), jedaPelangganBaru);
    }

    // Dipanggil dari tiap tombol bahan di dapur
    public void PilihBahan(BahanData b)
    {
        if (!pelangganMenunggu || b == null) return;
        if (BahanManager.Instance != null && !BahanManager.Instance.AdaStok(b)) return;
        if (dipilih.Contains(b)) return;

        // Papan catatan penuh: tidak bisa menambah bahan lagi
        int batasSlot = 5;
        if (dapurUI != null && dapurUI.ikonSlot != null && dapurUI.ikonSlot.Length > 0)
            batasSlot = dapurUI.ikonSlot.Length;
        else if (ikonSlot != null && ikonSlot.Length > 0)
            batasSlot = ikonSlot.Length;

        if (dipilih.Count >= batasSlot) return;

        dipilih.Add(b);
        UpdateDaftar();
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
    }

    // Tombol "Reset"
    public void ResetBahan()
    {
        dipilih.Clear();
        UpdateDaftar();
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
    }

    // Klik langsung salah satu slot papan catatan untuk menghapus bahan di slot tersebut
    public void HapusBahanDiSlot(int indeks)
    {
        if (!pelangganMenunggu || indeks < 0 || indeks >= dipilih.Count) return;
        dipilih.RemoveAt(indeks);
        UpdateDaftar();
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
    }

    // Tombol "Racik & Sajikan"
    public void Sajikan()
    {
        if (!pelangganMenunggu) return;
        if (resepAktif == null || dipilih.Count == 0) return; // Belum ada bahan: abaikan, jangan hukum pemain
        if (AudioManager.Instance != null && AudioManager.Instance.sfxSajikan != null)
            AudioManager.Instance.PutarSFX(AudioManager.Instance.sfxSajikan);

        char grade = GradeCalculator.Hitung(resepAktif, dipilih, semuaResep);

        // Kurangi stok setiap bahan yang dipakai & cek notifikasi kehabisan bahan
        List<string> namaHabis = null;
        List<string> namaMenipis = null;
        if (BahanManager.Instance != null)
        {
            foreach (var b in dipilih)
            {
                if (b == null) continue;
                int sisa = BahanManager.Instance.KurangiStok(b, 1);
                string namaRapi = b.id.Replace('_', ' ');
                if (sisa <= 0)
                {
                    if (namaHabis == null) namaHabis = new List<string>();
                    if (!namaHabis.Contains(namaRapi)) namaHabis.Add(namaRapi);
                }
                else if (sisa <= 2)
                {
                    if (namaMenipis == null) namaMenipis = new List<string>();
                    if (!namaMenipis.Contains(namaRapi)) namaMenipis.Add($"{namaRapi} ({sisa})");
                }
            }
        }

        Selesai(grade, false);

        if ((namaHabis != null || namaMenipis != null) && (panelNotifLevel == null || !panelNotifLevel.activeSelf))
        {
            TampilkanNotifStok(namaHabis, namaMenipis);
        }
    }

    void TampilkanNotifStok(List<string> namaHabis, List<string> namaMenipis)
    {
        if (panelNotifLevel == null || teksNotifLevel == null) return;

        if (imgNotifLevel != null && spriteNotifBiasa != null)
        {
            imgNotifLevel.sprite = spriteNotifBiasa;
            imgNotifLevel.color = Color.white;
        }

        if (namaHabis != null && namaHabis.Count > 0)
        {
            teksNotifLevel.text = $"<color=#B02A2A><b>Stok Habis:</b></color> {string.Join(", ", namaHabis)}! Isi ulang di menu Bahan.";
        }
        else if (namaMenipis != null && namaMenipis.Count > 0)
        {
            teksNotifLevel.text = $"<b>Stok Menipis:</b> {string.Join(", ", namaMenipis)}";
        }
        else
        {
            return;
        }

        panelNotifLevel.SetActive(true);
        CancelInvoke(nameof(SembunyikanNotifLevel));
        Invoke(nameof(SembunyikanNotifLevel), 3.5f);
    }

    // =====================================================================
    //  Hasil satu pelanggan
    // =====================================================================
    void Selesai(char grade, bool habisWaktu)
    {
        if (!pelangganMenunggu) return;
        pelangganMenunggu = false;
        sedangMemprosesPesanan = false;

        float p = pengaliEfekBar;
        bool racikanBerhasil = !habisWaktu && GradeCalculator.ApakahRacikanBerhasil(resepAktif, dipilih);

        if (habisWaktu)
        {
            habisWaktuHariIni++;
            kepuasanNPC = 0f;
            kesehatanNPC = Mathf.Clamp(kesehatanNPC - 5f, 0f, 100f); // Efek waktu habis / kelaparan
            kesehatan -= 1f * p;
            reputasi -= 1f * p;
        }
        else
        {
            int idx = grade - 'A';
            if (idx >= 0 && idx < jumlahGrade.Length) jumlahGrade[idx]++;

            // Pelanggan dihitung terlayani baik jika racikannya berhasil sesuai pesanan
            if (racikanBerhasil)
                baikHariIni++;

            // Bintang Buku Resep = penguasaan resep (AKURASI), bukan grade kesehatan.
            // Dengan begitu resep yang kurang sehat tetap bisa terbuka dan dipelajari.
            if (racikanBerhasil)
                KemajuanResep.Catat(resepAktif,
                    GradeCalculator.GradeAkurasi(GradeCalculator.Skor(resepAktif, dipilih)));

            // Grade (A-E) = tingkat KESEHATAN isi gelas (dari nilaiKesehatan tiap bahan).
            // 1. EFEK KE KESEHATAN PELANGGAN (Proposal Hal 4: Tabel Bar Kesehatan)
            switch (grade)
            {
                case 'A': kesehatanNPC += 5f; break;  // +5%
                case 'B': kesehatanNPC += 3f; break;  // +3%
                case 'C': kesehatanNPC += 1f; break;  // +1%
                case 'D': kesehatanNPC -= 3f; break;  // -3%
                case 'E': kesehatanNPC -= 5f; break;  // -5%
            }
            kesehatanNPC = Mathf.Clamp(kesehatanNPC, 0f, 100f);

            // 2. EFEK KE KEPUASAN PELANGGAN (Proposal Hal 4: Tabel Bar Kepuasan)
            if (racikanBerhasil)
                kepuasanNPC = Mathf.Clamp(kepuasanNPC + 1f, 0f, 100f);
            else
                kepuasanNPC = Mathf.Clamp(kepuasanNPC - 1f, 0f, 100f);

            // 3. EFEK MENGALIR KE BAR TOKO (Sesuai Proposal)
            switch (grade)
            {
                case 'A': kesehatan += 1f * p; break;   // Paling Sehat
                case 'B': kesehatan += 0.6f * p; break; // Sehat
                case 'C': kesehatan += 0.2f * p; break; // Sedang
                case 'D': kesehatan -= 0.6f * p; break; // Kurang Sehat
                case 'E': kesehatan -= 1f * p; break;   // Paling Tidak Sehat
            }

            // Efek ke reputasi: pesanan tepat memuaskan pelanggan, racikan salah mengecewakan
            reputasi += (racikanBerhasil ? 0.5f : -0.5f) * p;
        }

        // Pembayaran instan dari pelanggan & EXP jika racikan berhasil
        int bayaran = 0;
        if (racikanBerhasil)
        {
            switch (grade)
            {
                case 'A': bayaran = 6000; break; // Minuman sehat + tips
                case 'B': bayaran = 5500; break;
                case 'C': bayaran = 5000; break;
                case 'D': bayaran = 5000; break;
                case 'E': bayaran = 5000; break; // Menu pesanan (misal Caramel Macchiato) tetap dibayar penuh
            }

            uang += bayaran;
            uangDidapatHariIni += bayaran;
            totalMinumanTerjual++;
            AchievementManager.TambahProgres("tycoon", bayaran);
            if (grade == 'A' || grade == 'B')
                AchievementManager.TambahProgres("healthy_drinks", 1);

            int expDapat = 0;
            if (grade == 'A') expDapat = 15;
            else if (grade == 'B') expDapat = 10;
            else if (grade == 'C') expDapat = 5;

            if (expDapat > 0)
            {
                TambahExp(expDapat);
                expDidapatHariIni += expDapat;
            }
        }

        UpdateBarNPC();
        UpdateBar();
        UpdateHUD();

        if (!habisWaktu && TugasManager.Instance != null)
            TugasManager.Instance.CatatSajian(resepAktif, grade, racikanBerhasil, ProgresTimerPelanggan);

        TampilkanHasil(habisWaktu
            ? "<b><color=#C0392B>Waktu habis!</color></b>"
            : FormatHasilGrade(grade, resepAktif.namaMinuman, bayaran, racikanBerhasil));

        // Gelas hasil racikan muncul di meja (tidak muncul jika waktu habis atau campuran terlalu jauh dari resep mana pun)
        if (!habisWaktu) SetGelas(CariGambarHasil());
        else SetGelas(null);

        if (dapurSceneAktif)
        {
            TutupSceneDapur();
        }
        else if (panelDapur != null)
        {
            panelDapur.SetActive(false);
        }

        if (panelKasir != null) panelKasir.SetActive(true);
        SetHUD(true);

        Invoke(nameof(LanjutSetelahPelanggan), jedaPelangganBaru);
    }

    // Unload scene Dapur dengan aman: jika masih loading, tunggu sampai selesai dulu
    void TutupSceneDapur()
    {
        if (!dapurSceneAktif) return;
        dapurSceneAktif = false;

        var op = dapurLoadOp;
        dapurLoadOp = null;

        if (op != null && !op.isDone)
            op.completed += _ => SceneManager.UnloadSceneAsync(namaSceneDapur);
        else
            SceneManager.UnloadSceneAsync(namaSceneDapur);
    }

    // Dipanggil setelah tiap pelanggan selesai (terlayani, ditolak, atau waktu habis)
    void LanjutSetelahPelanggan()
    {
        if (kesehatan <= 0f)
        {
            hariSedangBerjalan = false;
            Kalah("Kesehatan toko habis. Kedai ditutup paksa.");
            return;
        }
        if (reputasi <= 0f)
        {
            hariSedangBerjalan = false;
            Kalah("Reputasi kedai habis. Pelanggan berhenti datang.");
            return;
        }

        // Selama jam toko belum tutup (sebelum jam 21.00), pelanggan terus datang!
        if (hariSedangBerjalan)
        {
            PelangganBaru();
        }
        else
        {
            AkhiriHari();
        }
    }

    // =====================================================================
    //  Akhir hari, menang, kalah
    // =====================================================================
    void AkhiriHari()
    {
        hariSedangBerjalan = false;

        // Jam tutup bisa datang sebelum LanjutSetelahPelanggan sempat dipanggil,
        // jadi kondisi kalah akibat bar habis harus dicek juga di sini.
        if (kesehatan <= 0f)
        {
            Kalah("Kesehatan toko habis. Kedai ditutup paksa.");
            return;
        }
        if (reputasi <= 0f)
        {
            Kalah("Reputasi kedai habis. Pelanggan berhenti datang.");
            return;
        }

        bool tercapai = baikHariIni >= targetHariIni;
        hariGagalBerturut = tercapai ? 0 : hariGagalBerturut + 1;
        if (TugasManager.Instance != null)
            TugasManager.Instance.CatatAkhirHari(tercapai);

        AchievementManager.Buka("first_day");
        if (HitungBintangToko() >= 5)
            AchievementManager.Buka("five_star");

        // Hadiah: EXP dan uang sudah terakumulasi instan per pelanggan
        int expHari = expDidapatHariIni;
        int uangHari = uangDidapatHariIni;

        string status = tercapai ? "(TARGET TERCAPAI)" : "(TARGET BELUM TERCAPAI)";
        string ringkasan = BuatRingkasan(status, expHari, uangHari);

        // Kalah: gagal target berturut-turut
        if (hariGagalBerturut >= maxHariGagalBerturut)
        {
            Kalah("Target harian gagal " + maxHariGagalBerturut + " hari berturut-turut.");
            return;
        }

        // Hari terakhir: hanya berlaku jika modeEndless dimatikan
        if (!modeEndless && hariKe >= JumlahHari)
        {
            bool menang = reputasi >= reputasiMenang && kesehatan >= kesehatanMenang;
            int bintang = HitungBintangToko();
            if (menang && bintang >= 5 && Application.CanStreamedLevelBeLoaded("GoodEnding"))
            {
                CancelInvoke();
                pelangganMenunggu = false;
                sedangMemprosesPesanan = false;
                SaveSystem.Hapus();
                AlurGoodEnding.Catat(hariKe, reputasi, kesehatan, bintang, false,
                    SceneManager.GetActiveScene().name, "MainMenu", uang, level, totalMinumanTerjual);
                SceneManager.LoadScene("GoodEnding");
            }
            else if (menang)
            {
                TampilkanRekap("Kamu Menang!",
                    "Kedaimu sehat dan terpercaya. Dinas Kesehatan memberi sertifikat!\n\n" + ringkasan,
                    "Main Lagi", AksiLanjut.MainLagi);
            }
            else
            {
                Kalah("Semua hari selesai, tapi syarat belum terpenuhi: reputasi minimal " +
                      reputasiMenang + " dan kesehatan minimal " + kesehatanMenang + ".");
            }
            return;
        }

        // Kondisi Menang Mode Endless: reputasi >= 60, kesehatan >= 55 & 5 Bintang penuh
        if (modeEndless && !sudahMenangEndless &&
            reputasi >= reputasiMenang && kesehatan >= kesehatanMenang && HitungBintangToko() >= 5)
        {
            sudahMenangEndless = true;
            SimpanProgresHariBerikutnya();
            if (Application.CanStreamedLevelBeLoaded("GoodEnding"))
            {
                CancelInvoke();
                pelangganMenunggu = false;
                sedangMemprosesPesanan = false;
                AlurGoodEnding.Catat(hariKe, reputasi, kesehatan, 5, true,
                    SceneManager.GetActiveScene().name, "MainMenu", uang, level, totalMinumanTerjual);
                SceneManager.LoadScene("GoodEnding");
            }
            else
            {
                TampilkanRekap("Kamu Menang! (5 Bintang)",
                    "Selamat! Reputasi dan kesehatan kedaimu mencapai 5 Bintang. Dinas Kesehatan memberi sertifikat Kedai Sehat!\n\n" + ringkasan,
                    "Lanjut Main", AksiLanjut.HariBerikutnya);
            }
            return;
        }

        SimpanProgresHariBerikutnya();
        TampilkanRekap("Hari " + hariKe + " Selesai", ringkasan,
            "Hari Berikutnya", AksiLanjut.HariBerikutnya);
    }

    void Kalah(string alasan)
    {
        hariSedangBerjalan = false;
        pelangganMenunggu = false;
        sedangMemprosesPesanan = false;
        CancelInvoke();

        if (Application.CanStreamedLevelBeLoaded("BadEnding"))
        {
            SaveSystem.Hapus();
            AlurBadEnding.Catat(alasan, hariKe, reputasi, kesehatan,
                SceneManager.GetActiveScene().name, "MainMenu");
            SceneManager.LoadScene("BadEnding");
            return;
        }

        string ringkasan = BuatRingkasan("(hari belum selesai)", 0, 0);
        TampilkanRekap("Game Over", alasan + "\n\n" + ringkasan, "Main Lagi", AksiLanjut.MainLagi);
    }

    // Tombol di panel rekap ("Hari Berikutnya" / "Main Lagi")
    public void Lanjut()
    {
        sedangDiRekap = false;
        if (rekapSceneAktif)
        {
            rekapSceneAktif = false;
            SceneManager.UnloadSceneAsync(namaSceneRekap);
        }
        else if (panelRekap != null)
        {
            panelRekap.SetActive(false);
        }

        if (aksiLanjut == AksiLanjut.HariBerikutnya)
        {
            hariKe++;
            MulaiHari();
        }
        else
        {
            MulaiGameBaru();
        }
    }

    void TampilkanRekap(string judul, string isi, string teksTombol, AksiLanjut aksi)
    {
        pelangganMenunggu = false;
        sedangMemprosesPesanan = false;
        sedangDiRekap = true;
        aksiLanjut = aksi;

        // Game Over / Menang: hapus save supaya tombol Resume di menu nonaktif
        if (aksi == AksiLanjut.MainLagi) SaveSystem.Hapus();

        TampilkanHasil("");

        rekapAwalan = (!string.IsNullOrEmpty(ringkasanTerakhir) && isi.EndsWith(ringkasanTerakhir))
            ? isi.Substring(0, isi.Length - ringkasanTerakhir.Length)
            : "";

        pendingJudulRekap = judul;
        pendingIsiRekap = isi;
        pendingTombolRekap = teksTombol;

        SetHUD(false);

        if (dapurSceneAktif)
        {
            TutupSceneDapur();
        }
        else if (panelDapur != null)
        {
            panelDapur.SetActive(false);
        }

        if (panelRekap != null)
        {
            if (teksJudulRekap != null) teksJudulRekap.text = judul;
            if (teksIsiRekap != null) teksIsiRekap.text = isi;
            if (teksTombolLanjut != null) teksTombolLanjut.text = teksTombol;
            panelRekap.SetActive(true);
        }
        else if (gunakanMultiScene && !string.IsNullOrEmpty(namaSceneRekap))
        {
            if (!rekapSceneAktif)
            {
                rekapSceneAktif = true;
                SceneManager.LoadSceneAsync(namaSceneRekap, LoadSceneMode.Additive);
            }
            else if (rekapUI != null)
            {
                HubungkanRekap(rekapUI);
            }
        }

        UpdateHUD();
    }

    string BuatRingkasan(string statusTarget, int expHari, int uangHari)
    {
        rekapStatus = statusTarget;
        rekapExp = expHari;
        rekapUang = uangHari;

        var sb = new StringBuilder();
        sb.AppendLine("Pelanggan dilayani baik: " + baikHariIni + " / " + targetHariIni + "  " + statusTarget);
        sb.AppendLine("Grade   A:" + jumlahGrade[0] + "   B:" + jumlahGrade[1] + "   C:" + jumlahGrade[2] +
                      "   D:" + jumlahGrade[3] + "   E:" + jumlahGrade[4]);
        sb.AppendLine("Ditolak: " + ditolakHariIni + "    Waktu habis: " + habisWaktuHariIni);
        sb.AppendLine();
        sb.AppendLine("Kesehatan toko: " + kesehatan.ToString("0.0"));
        sb.AppendLine("Reputasi toko: " + reputasi.ToString("0.0"));
        sb.AppendLine("Rating Kedai: " + HitungBintangToko() + "/5 Bintang");

        if (expHari > 0 || uangHari > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Hadiah: +" + expHari + " EXP, +Rp " + uangHari.ToString("N0"));
            string gelar = level >= 30 ? "Master Barista" : (level >= 10 ? "Barista Terampil" : "Barista Magang");
            sb.AppendLine($"Level {level}/{LEVEL_MAKS} ({exp}/{ExpTargetLevelSaatIni} EXP - {gelar}), Rp {uang:N0}");
        }
        ringkasanTerakhir = sb.ToString();
        return ringkasanTerakhir;
    }

    // Segarkan teks rekap (mis. saldo uang setelah membeli upgrade) tanpa mengubah isi lainnya
    void RefreshTeksRekap()
    {
        if (!sedangDiRekap) return;

        string baru = rekapAwalan + BuatRingkasan(rekapStatus, rekapExp, rekapUang);
        pendingIsiRekap = baru;

        if (teksIsiRekap != null && panelRekap != null) teksIsiRekap.text = baru;
        if (rekapUI != null && rekapUI.teksIsiRekap != null) rekapUI.teksIsiRekap.text = baru;
    }

    // =====================================================================
    //  Tampilan
    // =====================================================================
    void UpdateBar()
    {
        kesehatan = Mathf.Clamp(kesehatan, 0f, 100f);
        reputasi = Mathf.Clamp(reputasi, 0f, 100f);

        if (barKesehatan != null) barKesehatan.value = kesehatan / 100f;
        if (barReputasi != null) barReputasi.value = reputasi / 100f;

        UpdateBintangToko();
    }

    public int HitungBintangToko()
    {
        float terendah = Mathf.Min(kesehatan, reputasi);
        if (terendah >= batasMenangBintang5) return 5;
        float langkah = Mathf.Max(1f, (batasMenangBintang5 - 25f) / 5f);
        return Mathf.Clamp(Mathf.FloorToInt((terendah - 25f) / langkah), 0, 4);
    }

    public void UpdateBintangToko()
    {
        if ((ikonBintangToko == null || ikonBintangToko.Length == 0) && panelHUD != null)
        {
            var existing = panelHUD.transform.Find("BarBintangToko");
            if (existing != null)
            {
                var imgs = existing.GetComponentsInChildren<Image>(true);
                if (imgs.Length == 6)
                {
                    ikonBintangToko = new Image[5];
                    System.Array.Copy(imgs, 1, ikonBintangToko, 0, 5);
                }
            }
        }
        if (ikonBintangToko == null || ikonBintangToko.Length == 0) return;

        int bintang = Application.isPlaying
            ? HitungBintangToko()
            : Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(kesehatanAwal, reputasiAwal) - 25f) / Mathf.Max(1f, (batasMenangBintang5 - 25f) / 5f)), 0, 4);
        for (int i = 0; i < ikonBintangToko.Length; i++)
        {
            if (ikonBintangToko[i] == null) continue;
            bool aktif = i < bintang;
            if (spriteBintangPenuh != null && spriteBintangKosong != null)
            {
                ikonBintangToko[i].sprite = aktif ? spriteBintangPenuh : spriteBintangKosong;
                ikonBintangToko[i].color = Color.white;
            }
            else
            {
                ikonBintangToko[i].color = aktif
                    ? new Color(1f, 0.84f, 0.22f, 1f)
                    : new Color(0.35f, 0.28f, 0.20f, 0.55f);
            }
        }
    }

    void UpdateBarNPC()
    {
        if (barKepuasanNPC != null)
            barKepuasanNPC.value = Mathf.Clamp01(kepuasanNPC / 100f);
        if (barKesehatanNPC != null)
            barKesehatanNPC.value = Mathf.Clamp01(kesehatanNPC / 100f);
    }

    void UpdateHUD()
    {
        if (teksHari != null)
            teksHari.text = modeEndless ? ("Hari " + hariKe) : ("Hari " + hariKe + "/" + JumlahHari);

        if (teksLevel != null)
        {
            string infoExp = level >= LEVEL_MAKS ? "MAX" : $"{exp}/{ExpTargetLevelSaatIni}";
            teksLevel.text = $"Lv.{level} ({infoExp})";
        }

        if (badgeTechTree != null)
        {
            bool siapBeli = BahanManager.Instance != null &&
                            (BahanManager.Instance.AdaBahanSiapBeli(level, uang) || BahanManager.Instance.AdaBahanStokHabis());
            badgeTechTree.SetActive(siapBeli);
        }

        if (teksTarget != null)
            teksTarget.text = $"Target: {baikHariIni}/{targetHariIni}  |  <size=85%>Pelanggan: {sudahDatang}</size>";

        if (teksUangKasir != null)
            teksUangKasir.text = "Rp " + uang.ToString("N0");

        UpdateWaktuHarian();
    }

    /// <summary>
    /// Menghitung jam operasional kedai (09:00 s.d. 21:00) secara realtime berdasarkan durasiHariDetik,
    /// dan otomatis mengganti background kasir (kasir.png saat siang -> kasir_malam.png saat malam).
    /// </summary>
    void UpdateWaktuHarian()
    {
        // Progres hari dari 0.0 s.d. 1.0 berdasarkan detik nyata
        float progres = Mathf.Clamp01(timerHariBerjalan / durasiHariDetik);

        // Jam berjalan dari jamBuka (9) sampai jamTutup (21)
        float jamDesimal = Mathf.Lerp(jamBuka, jamTutup, progres);
        int jam = Mathf.FloorToInt(jamDesimal);

        // Menit bergerak halus (0 s.d. 59), dibulatkan per 5 menit agar natural
        int menit = Mathf.FloorToInt((jamDesimal - jam) * 60f);
        menit = (menit / 5) * 5; // kelipatan 5 menit

        bool adalahMalam = jam >= 18;

        // Ganti background kasir (Siang / Malam)
        if (gambarBgKasir != null)
        {
            if (adalahMalam && spriteBgMalam != null)
            {
                if (gambarBgKasir.sprite != spriteBgMalam)
                    gambarBgKasir.sprite = spriteBgMalam;
            }
            else if (!adalahMalam && spriteBgSiang != null)
            {
                if (gambarBgKasir.sprite != spriteBgSiang)
                    gambarBgKasir.sprite = spriteBgSiang;
            }
        }

        // Update teks HUD: misal "09.15 Pagi" atau "10.00 Pagi"
        if (teksJam != null)
        {
            string labelWaktu = adalahMalam ? "Malam" : (jam >= 15 ? "Sore" : (jam >= 11 ? "Siang" : "Pagi"));
            teksJam.text = $"{jam:D2}.{menit:D2} {labelWaktu}";
        }
    }

    // Gambar minuman dari resep yang paling mirip dengan racikan pemain.
    // Mengembalikan null kalau racikan tidak mirip minuman mana pun.
    Sprite CariGambarHasil()
    {
        ResepData terbaik = null;
        float skorTerbaik = float.MinValue;

        foreach (var r in semuaResep)
        {
            if (r == null) continue;

            float s = GradeCalculator.Skor(r, dipilih);

            // Kalau seri, utamakan resep yang dipesan pelanggan
            if (s > skorTerbaik || (Mathf.Approximately(s, skorTerbaik) && r == resepAktif))
            {
                skorTerbaik = s;
                terbaik = r;
            }
        }

        if (terbaik == null || skorTerbaik < skorMinimalGelas) return null;
        return terbaik.gambarMinuman;
    }

    void SetGelas(Sprite sprite)
    {
        if (gambarGelas == null) return;

        if (sprite == null)
        {
            gambarGelas.gameObject.SetActive(false);
            return;
        }

        gambarGelas.sprite = sprite;
        gambarGelas.gameObject.SetActive(true);
    }

    // Menampilkan teks hasil di kartu. Teks kosong = kartu disembunyikan.
    void TampilkanHasil(string teks)
    {
        if (teksHasil != null) teksHasil.text = teks;
        bool adaHasil = !string.IsNullOrEmpty(teks);
        if (panelHasil != null) panelHasil.SetActive(adaHasil);
        if (panelDialog != null) panelDialog.SetActive(!adaHasil);
        if (barTimer != null) barTimer.gameObject.SetActive(!adaHasil);
        if (!adaHasil) SetGelas(null);
    }

    // Tiga baris: "Grade A (Tingkat Kesehatan)", nama minuman, dan nilai pembayaran instan
    string FormatHasilGrade(char grade, string namaMinuman, int bayaran = -1, bool racikanBerhasil = true)
    {
        string barisBayar = "";
        if (bayaran > 0)
        {
            barisBayar = "\n<size=80%><color=#278246><b>+Rp " + bayaran.ToString("N0") + "</b></color></size>";
        }
        else if (bayaran == 0)
        {
            barisBayar = "\n<size=70%><color=#C0392B><i>Tidak sesuai pesanan (tidak dibayar)</i></color></size>";
        }

        string infoKesehatan = GradeCalculator.LabelKesehatan(grade);
        string namaTampil = racikanBerhasil ? namaMinuman : "Tidak sesuai pesanan";

        return "<b>Grade <size=140%><color=" + WarnaGrade(grade) + ">" + grade + "</color></size></b> <size=70%>(" + infoKesehatan + ")</size>\n" +
               "<size=65%>" + namaTampil + "</size>" + barisBayar;
    }

    string WarnaGrade(char grade)
    {
        switch (grade)
        {
            case 'A': return "#3E9B4F"; // hijau
            case 'B': return "#7BA83A"; // hijau muda
            case 'C': return "#D9992B"; // kuning
            case 'D': return "#D9692B"; // oranye
            default:  return "#C0392B"; // merah
        }
    }

    void UpdateDaftar()
    {
        // Slot lingkaran di papan catatan: tampilkan ikon bahan yang sudah dipilih
        Image[] slots = (dapurUI != null && dapurUI.ikonSlot != null && dapurUI.ikonSlot.Length > 0)
            ? dapurUI.ikonSlot
            : ikonSlot;

        if (slots != null)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;

                bool terisi = i < dipilih.Count;
                slots[i].gameObject.SetActive(terisi);
                if (terisi) slots[i].sprite = dipilih[i].ikon;
            }
        }

        TMP_Text tDaftar = (dapurUI != null && dapurUI.teksDaftarBahan != null)
            ? dapurUI.teksDaftarBahan
            : teksDaftarBahan;

        if (tDaftar != null)
        {
            tDaftar.text = dipilih.Count == 0
                ? "Pilih bahan..."
                : string.Join(", ", dipilih.ConvertAll(x => x.id.Replace('_', ' ')));
        }

        if (dapurUI != null)
            dapurUI.PerbaruiVisualRacikan(dipilih);
    }

    // =====================================================================
    //  Jembatan Multi-Scene (DapurUI & RekapUI)
    // =====================================================================
    public void HubungkanDapur(DapurUI ui)
    {
        dapurUI = ui;
        if (ui.teksHintDapur != null && resepAktif != null)
            ui.teksHintDapur.text = resepAktif.AmbilHint(tingkatHint);

        UpdateDaftar();
    }

    public void LepasDapur(DapurUI ui)
    {
        if (dapurUI == ui) dapurUI = null;
    }

    public void HubungkanRekap(RekapUI ui)
    {
        rekapUI = ui;
        if (rekapUI.teksJudulRekap != null) rekapUI.teksJudulRekap.text = pendingJudulRekap;
        if (rekapUI.teksIsiRekap != null) rekapUI.teksIsiRekap.text = pendingIsiRekap;
        if (rekapUI.teksTombolLanjut != null) rekapUI.teksTombolLanjut.text = pendingTombolRekap;
    }

    public void LepasRekap(RekapUI ui)
    {
        if (rekapUI == ui) rekapUI = null;
    }

    // =====================================================================
    //  Variasi Visual Karakter Pelanggan
    // =====================================================================
    void GantiVisualPelanggan()
    {
        if (gambarPelanggan == null)
        {
            var p = GameObject.Find("Pelanggan");
            if (p != null) gambarPelanggan = p.GetComponent<Image>();
        }

        if (gambarPelanggan == null) return;

        // DI AKHIR PEKAN (Hari ke-7, 14, 21, ...) & MENDEKATI JAM TUTUP (>= 19.30): Petugas Dinkes datang menginspeksi!
        float progresHari = Mathf.Clamp01(timerHariBerjalan / durasiHariDetik);
        if (!dinkesSudahDatang && JumlahHari > 0 && hariKe % JumlahHari == 0 && progresHari >= 0.85f && spritePetugasDinkes != null)
        {
            dinkesSudahDatang = true;
            gambarPelanggan.sprite = spritePetugasDinkes;
            gambarPelanggan.preserveAspect = true;
            return;
        }

        // Pelanggan biasa
        if (variasiPelanggan == null || variasiPelanggan.Length == 0) return;

        // Pilih variasi karakter secara acak; jika ada > 1, hindari karakter yang sama persis berturut-turut
        int idx = Random.Range(0, variasiPelanggan.Length);
        if (variasiPelanggan.Length > 1 && idx == indeksPelangganSebelumnya)
        {
            idx = (idx + 1) % variasiPelanggan.Length;
        }
        indeksPelangganSebelumnya = idx;

        if (variasiPelanggan[idx] != null)
        {
            gambarPelanggan.sprite = variasiPelanggan[idx];
            gambarPelanggan.preserveAspect = true;
        }
    }

#if UNITY_EDITOR
    /// <summary>
    /// Failsafe Editor: Memuat semua sprite pelanggan dari Assets/Aset-Game/Karakter
    /// secara otomatis jika daftar variasiPelanggan masih kosong di Inspector.
    /// </summary>
    public void MuatVariasiPelangganOtomatis()
    {
        var list = new List<Sprite>();
        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Aset-Game/Karakter" });
        foreach (var g in guids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
            string filename = System.IO.Path.GetFileNameWithoutExtension(path).ToLower();
            if (filename.StartsWith("pelanggan_"))
            {
                var sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null && !list.Contains(sp)) list.Add(sp);
            }
        }
        if (list.Count > 0)
        {
            variasiPelanggan = list.ToArray();
        }
    }
#endif

    /// <summary>
    /// Membeli upgrade penambahan waktu meracik (+5 detik) seharga Rp 20.000.
    /// </summary>
    public bool BeliUpgradeTimer(int harga = 20000)
    {
        // Hanya boleh dari layar rekap (antar hari), supaya checkpoint tetap konsisten
        if (!sedangDiRekap || aksiLanjut != AksiLanjut.HariBerikutnya) return false;
        if (uang < harga || punyaUpgradeTimer) return false;

        uang -= harga;
        punyaUpgradeTimer = true;

        SimpanProgresHariBerikutnya();

        UpdateHUD();
        RefreshTeksRekap();
        return true;
    }

    public int HariKeSaatIni => hariKe;

    /// <summary>
    /// Memberikan bonus uang & reputasi dari kuis singkat edukasi SDGs di layar Rekap.
    /// </summary>
    public bool BeriBonusKuisSDG(int bonusUang = 2000, int bonusReputasi = 2)
    {
        if (!sedangDiRekap || aksiLanjut != AksiLanjut.HariBerikutnya) return false;

        uang += bonusUang;
        reputasi = Mathf.Clamp(reputasi + bonusReputasi, 0, 100);

        SimpanProgresHariBerikutnya();

        UpdateHUD();
        RefreshTeksRekap();
        return true;
    }

    /// <summary>
    /// Menyimpan checkpoint untuk awal hari berikutnya saat pemain masih berada di layar Rekap.
    /// </summary>
    void SimpanProgresHariBerikutnya()
    {
        int hariAsli = hariKe;
        hariKe = modeEndless ? (hariKe + 1) : Mathf.Min(hariKe + 1, JumlahHari);
        SimpanProgres();
        hariKe = hariAsli;
    }

    /// <summary>
    /// Membeli/membuka bahan baru dari panel Tech Tree menggunakan uang toko.
    /// Progres tidak disimpan di tengah hari agar checkpoint tetap konsisten di awal hari (MulaiHari).
    /// </summary>
    public bool BeliBahan(BahanData bahan)
    {
        if (bahan == null || BahanManager.Instance == null) return false;
        if (!BahanManager.Instance.BisaDibeli(bahan, level, uang)) return false;

        uang -= bahan.hargaBeli;
        BahanManager.Instance.BukaBahan(bahan);
        if (TugasManager.Instance != null)
            TugasManager.Instance.CatatAktivitasBahan();

        UpdateHUD();
        return true;
    }

    /// <summary>
    /// Memberikan hadiah dari klaim Tugas Harian atau Mingguan.
    /// </summary>
    public void BeriHadiahTugas(int tambahUang, int tambahExp, float tambahRep, float tambahKes)
    {
        if (tambahUang > 0) uang += tambahUang;
        if (tambahExp > 0) TambahExp(tambahExp);
        if (tambahRep > 0f) reputasi += tambahRep;
        if (tambahKes > 0f) kesehatan += tambahKes;
        UpdateBar();
        UpdateHUD();
    }

    /// <summary>
    /// Mengisi ulang stok bahan yang sudah dimiliki menggunakan uang toko.
    /// Jika terjadi kebuntuan (semua resep habis stok dan uang kurang), berikan bantuan darurat gratis.
    /// </summary>
    public bool RestockBahan(BahanData bahan)
    {
        if (bahan == null || BahanManager.Instance == null) return false;
        if (!BahanManager.Instance.SudahDibeli(bahan)) return false;

        int stokSekarang = BahanManager.Instance.AmbilStok(bahan);
        if (stokSekarang >= Mathf.Max(1, bahan.stokMaks)) return false;

        int biaya = bahan.HargaRestockEfektif;
        if (uang >= biaya)
        {
            uang -= biaya;
            BahanManager.Instance.TambahStok(bahan, Mathf.Max(1, bahan.jumlahPerRestock));
            if (TugasManager.Instance != null)
                TugasManager.Instance.CatatAktivitasBahan();
            UpdateHUD();
            return true;
        }

        // Pengaman anti-deadlock: jika stok 0 dan tidak ada satu pun resep yang bisa diracik serta uang kurang
        if (stokSekarang <= 0 && BahanManager.Instance.AmbilResepAdaStok(semuaResep).Count == 0)
        {
            BahanManager.Instance.TambahStok(bahan, 5);
            UpdateHUD();
            return true;
        }

        return false;
    }
}