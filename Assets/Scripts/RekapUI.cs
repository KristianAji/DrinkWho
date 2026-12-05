using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement; // Tambahkan ini di atas

public class RekapUI : MonoBehaviour
{
    [Header("UI Teks Rekap")]
    public TMP_Text teksJudulRekap;
    public TMP_Text teksIsiRekap;
    public TMP_Text teksTombolLanjut;

    [Header("Tombol")]
    public Button btnLanjut;
    public Button btnMenuUtama;

    [Header("Upgrade Kedai (Opsional)")]
    public Button btnUpgradeTimer;
    public TMP_Text teksBtnUpgrade;

    [Header("Kartu Edukasi & Kuis SDGs")]
    public Image bgBadgeSDG;
    public TMP_Text teksBadgeSDG;
    public TMP_Text teksJudulEdukasi;
    public TMP_Text teksIsiFakta;
    public TMP_Text teksPertanyaanKuis;
    public Button btnJawabanA;
    public TMP_Text teksJawabanA;
    public Button btnJawabanB;
    public TMP_Text teksJawabanB;
    public TMP_Text teksFeedbackKuis;
    public Button btnGantiFakta;

    private struct FaktaSDG
    {
        public bool isSdg3;
        public string judul;
        public string fakta;
        public string pertanyaan;
        public string opsiA;
        public string opsiB;
        public int jawabanBenar; // 0 = A, 1 = B

        public FaktaSDG(bool isSdg3, string judul, string fakta, string pertanyaan, string opsiA, string opsiB, int jawabanBenar)
        {
            this.isSdg3 = isSdg3;
            this.judul = judul;
            this.fakta = fakta;
            this.pertanyaan = pertanyaan;
            this.opsiA = opsiA;
            this.opsiB = opsiB;
            this.jawabanBenar = jawabanBenar;
        }
    }

    private static readonly FaktaSDG[] DaftarFaktaSDG =
    {
        new FaktaSDG(
            true,
            "Batas Gula Harian WHO",
            "WHO menyarankan batas konsumsi gula tambahan maksimal 25 gram (sekitar 6 sendok teh) per hari agar terhindar dari risiko diabetes dan obesitas.",
            "Berapa batas aman gula tambahan harian menurut WHO?",
            "Maksimal ~25 gram (6 sdt)",
            "Bebas sampai 100 gram",
            0
        ),
        new FaktaSDG(
            false,
            "Sampah Gelas Plastik Sekali Pakai",
            "Gelas plastik sekali pakai butuh ratusan tahun untuk terurai. Membiasakan pelanggan membawa tumbler atau memakai kemasan kertas membantu menekan limbah plastik.",
            "Langkah mana yang paling mendukung pengurangan sampah kedai?",
            "Selalu pakai sedotan & gelas plastik",
            "Dukung tumbler & kemasan ramah lingkungan",
            1
        ),
        new FaktaSDG(
            true,
            "Khasiat Jahe Merah & Madu",
            "Jahe mengandung gingerol yang membantu meredakan peradangan dan menghangatkan tubuh, sedangkan madu murni kaya antioksidan alami pengganti pemanis buatan.",
            "Apa manfaat utama racikan jahe dan madu bagi pelanggan?",
            "Menghangatkan tubuh & kaya antioksidan",
            "Hanya menambah kadar pewarna",
            0
        ),
        new FaktaSDG(
            false,
            "Cegah Limbah Bahan (Food Waste)",
            "Membaca pesanan pelanggan dengan teliti sebelum meracik mencegah bahan terbuang percuma. Konsumsi bahan yang bijak adalah inti dari produksi bertanggung jawab.",
            "Mengapa kita perlu memeriksa resep sebelum menekan tombol Reset?",
            "Agar cepat membuang stok lama",
            "Untuk mengurangi limbah bahan terbuang",
            1
        ),
        new FaktaSDG(
            true,
            "Serat Alami dari Chia Seed",
            "Satu sendok makan chia seed mengandung serat tinggi dan omega-3 yang membantu menjaga pencernaan sehat serta memberi rasa kenyang lebih lama.",
            "Kandungan unggulan apa yang ada pada chia seed?",
            "Serat tinggi & omega-3",
            "Gula rafinasi & kafein",
            0
        ),
        new FaktaSDG(
            false,
            "Alternatif Susu Nabati (Oat Milk)",
            "Produksi oat milk umumnya menghasilkan emisi karbon dan penggunaan air jauh lebih rendah dibanding susu sapi, serta ramah bagi pelanggan intoleran laktosa.",
            "Apa keunggulan oat milk dari sisi lingkungan dan kesehatan?",
            "Emisi lebih rendah & bebas laktosa",
            "Membutuhkan air lebih banyak",
            0
        ),
        new FaktaSDG(
            true,
            "Hidrasi Alami Air Kelapa",
            "Air kelapa segar mengandung elektrolit alami seperti kalium dan magnesium yang cepat menggantikan cairan tubuh tanpa tambahan pemanis sintetis.",
            "Mengapa air kelapa lebih sehat dari minuman bersoda?",
            "Mengandung pewarna & gula tinggi",
            "Kaya elektrolit alami tanpa soda",
            1
        ),
        new FaktaSDG(
            true,
            "Pemanis & Aroma Alami Kayu Manis",
            "Kayu manis memberi rasa manis hangat secara alami sehingga kita bisa mengurangi takaran gula tambahan dan membantu menjaga kestabilan gula darah.",
            "Bagaimana peran kayu manis dalam minuman sehat?",
            "Membantu kurangi gula tambahan",
            "Membuat minuman jadi sangat pahit",
            0
        )
    };

    private int indeksFaktaAktif;
    private bool sudahJawabKuis;

    private static readonly Color WarnaBadgeSdg3 = new Color(0.18f, 0.54f, 0.36f, 1f);
    private static readonly Color WarnaBadgeSdg12 = new Color(0.09f, 0.48f, 0.56f, 1f);
    private static readonly Color WarnaBtnNormal = new Color(0.96f, 0.88f, 0.70f, 1f);
    private static readonly Color WarnaBtnBenar = new Color(0.76f, 0.93f, 0.80f, 1f);
    private static readonly Color WarnaBtnSalah = new Color(0.97f, 0.80f, 0.80f, 1f);

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.HubungkanRekap(this);
        }

        if (btnLanjut != null)
        {
            btnLanjut.onClick.RemoveAllListeners();
            btnLanjut.onClick.AddListener(() =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
                if (GameManager.Instance != null) GameManager.Instance.Lanjut();
            });
        }

        // 2. Tambahkan aksi untuk tombol Menu Utama
        if (btnMenuUtama != null)
        {
            btnMenuUtama.onClick.RemoveAllListeners();
            btnMenuUtama.onClick.AddListener(() =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
                Time.timeScale = 1f;
                SceneManager.LoadScene("MainMenu");
            });
        }

        // 3. Tombol Beli Upgrade Timer
        if (btnUpgradeTimer != null)
        {
            if (teksBtnUpgrade == null)
                teksBtnUpgrade = btnUpgradeTimer.GetComponentInChildren<TMP_Text>();

            btnUpgradeTimer.onClick.RemoveAllListeners();
            btnUpgradeTimer.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null && GameManager.Instance.BeliUpgradeTimer(20000))
                {
                    PerbaruiTampilanUpgrade();
                    if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
                }
            });
        }

        PerbaruiTampilanUpgrade();
        InisialisasiEdukasiSDG();
    }

    void InisialisasiEdukasiSDG()
    {
        int hari = GameManager.Instance != null ? GameManager.Instance.HariKeSaatIni : 1;
        indeksFaktaAktif = Mathf.Abs(hari - 1) % DaftarFaktaSDG.Length;
        sudahJawabKuis = false;

        if (btnJawabanA != null)
        {
            btnJawabanA.onClick.RemoveAllListeners();
            btnJawabanA.onClick.AddListener(() => JawabKuisSDG(0));
        }

        if (btnJawabanB != null)
        {
            btnJawabanB.onClick.RemoveAllListeners();
            btnJawabanB.onClick.AddListener(() => JawabKuisSDG(1));
        }

        if (btnGantiFakta != null)
        {
            btnGantiFakta.onClick.RemoveAllListeners();
            btnGantiFakta.onClick.AddListener(() =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
                indeksFaktaAktif = (indeksFaktaAktif + 1) % DaftarFaktaSDG.Length;
                TampilkanFaktaSDG();
            });
        }

        TampilkanFaktaSDG();
    }

    void TampilkanFaktaSDG()
    {
        var item = DaftarFaktaSDG[indeksFaktaAktif];

        if (bgBadgeSDG != null)
            bgBadgeSDG.color = item.isSdg3 ? WarnaBadgeSdg3 : WarnaBadgeSdg12;
        if (teksBadgeSDG != null)
            teksBadgeSDG.text = item.isSdg3 ? "FAKTA KESEHATAN" : "PEDULI LINGKUNGAN";

        if (teksJudulEdukasi != null) teksJudulEdukasi.text = item.judul;
        if (teksIsiFakta != null) teksIsiFakta.text = item.fakta;
        if (teksPertanyaanKuis != null) teksPertanyaanKuis.text = item.pertanyaan;
        if (teksJawabanA != null) teksJawabanA.text = "A. " + item.opsiA;
        if (teksJawabanB != null) teksJawabanB.text = "B. " + item.opsiB;

        if (btnJawabanA != null)
        {
            btnJawabanA.interactable = !sudahJawabKuis;
            if (btnJawabanA.image != null) btnJawabanA.image.color = WarnaBtnNormal;
        }
        if (btnJawabanB != null)
        {
            btnJawabanB.interactable = !sudahJawabKuis;
            if (btnJawabanB.image != null) btnJawabanB.image.color = WarnaBtnNormal;
        }

        if (teksFeedbackKuis != null)
        {
            teksFeedbackKuis.text = sudahJawabKuis ? "Kuis hari ini sudah dijawab." : "";
            teksFeedbackKuis.color = new Color(0.24f, 0.15f, 0.14f, 1f);
        }
    }

    void JawabKuisSDG(int pilihan)
    {
        if (sudahJawabKuis) return;
        sudahJawabKuis = true;

        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();

        var item = DaftarFaktaSDG[indeksFaktaAktif];
        bool benar = pilihan == item.jawabanBenar;

        if (btnJawabanA != null)
        {
            btnJawabanA.interactable = false;
            if (btnJawabanA.image != null)
                btnJawabanA.image.color = item.jawabanBenar == 0 ? WarnaBtnBenar : (pilihan == 0 ? WarnaBtnSalah : WarnaBtnNormal);
        }
        if (btnJawabanB != null)
        {
            btnJawabanB.interactable = false;
            if (btnJawabanB.image != null)
                btnJawabanB.image.color = item.jawabanBenar == 1 ? WarnaBtnBenar : (pilihan == 1 ? WarnaBtnSalah : WarnaBtnNormal);
        }

        if (benar)
        {
            AchievementManager.TambahProgres("quiz_master", 1);
            bool dapatBonus = GameManager.Instance != null && GameManager.Instance.BeriBonusKuisSDG(2000, 2);
            PerbaruiTampilanUpgrade();
            if (teksFeedbackKuis != null)
            {
                teksFeedbackKuis.text = dapatBonus
                    ? "Benar! +Rp 2.000 & +2 Reputasi"
                    : "Benar! Pengetahuanmu mantap!";
                teksFeedbackKuis.color = new Color(0.11f, 0.45f, 0.25f, 1f);
            }
        }
        else
        {
            if (teksFeedbackKuis != null)
            {
                teksFeedbackKuis.text = "Kurang tepat! Cek fakta di atas ya.";
                teksFeedbackKuis.color = new Color(0.75f, 0.18f, 0.18f, 1f);
            }
        }
    }

    public void PerbaruiTampilanUpgrade()
    {
        if (btnUpgradeTimer == null) return;

        if (GameManager.Instance != null)
        {
            if (GameManager.Instance.punyaUpgradeTimer)
            {
                btnUpgradeTimer.interactable = false;
                if (teksBtnUpgrade != null) teksBtnUpgrade.text = "Timer +5s (DIMILIKI)";
            }
            else
            {
                bool cukupUang = GameManager.Instance.UangSaatIni >= 20000;
                btnUpgradeTimer.interactable = cukupUang;
                if (teksBtnUpgrade != null) teksBtnUpgrade.text = "Beli Timer +5s (Rp 20.000)";
            }
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LepasRekap(this);
        }
    }
}