using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Menyimpan ringkasan progres pemain saat memicu scene Bad Ending ("Lampu yang Padam").
/// </summary>
public static class AlurBadEnding
{
    public static bool AdaData;
    public static string Alasan = "Kedai terpaksa tutup karena kehilangan kepercayaan pelanggan.";
    public static int Hari = 1;
    public static float Reputasi = 0f;
    public static float Kesehatan = 0f;
    public static string SceneCobaLagi = "Kasir";
    public static string SceneMenuUtama = "MainMenu";

    public static void Catat(string alasan, int hari, float reputasi, float kesehatan,
                             string sceneCobaLagi = "Kasir", string sceneMenuUtama = "MainMenu")
    {
        AdaData = true;
        Alasan = string.IsNullOrWhiteSpace(alasan)
            ? "Kedai terpaksa tutup karena kehilangan kepercayaan pelanggan."
            : alasan;
        Hari = hari;
        Reputasi = reputasi;
        Kesehatan = kesehatan;
        SceneCobaLagi = string.IsNullOrEmpty(sceneCobaLagi) ? "Kasir" : sceneCobaLagi;
        SceneMenuUtama = string.IsNullOrEmpty(sceneMenuUtama) ? "MainMenu" : sceneMenuUtama;
    }

    public static void Reset()
    {
        AdaData = false;
    }
}

/// <summary>
/// Mengatur alur cutscene BAD ENDING: "Lampu yang Padam".
/// Adegan:
/// 1. Kedai sepi & mendung, kursi terbalik di atas meja, pemain berdiri di depan kasir kosong.
/// 2. Suara Presenter TV (V.O.) mengabarkan kedai ditutup sementara.
/// 3. Sorotan kamera ke papan "Minuman jujur, bahan jelas" yang miring dan berdebu.
/// 4. Monolog penyesalan pemilik kedai ([NAMA]).
/// 5. Papan digulung, lampu dimatikan, layar perlahan menggelap lalu menampilkan kartu Game Over.
/// </summary>
public class BadEndingManager : MonoBehaviour
{
    [Header("Identitas Pemain")]
    [Tooltip("Nama pemilik kedai yang ditampilkan pada dialog penutup ([NAMA]).")]
    public string namaPemain = "Barista";

    [Header("Elemen Visual Adegan")]
    public RectTransform latarRect;
    public RectTransform rtBarista;
    public CanvasGroup cgBarista;
    public RectTransform rtTvBerita;
    public CanvasGroup cgTvBerita;
    public RectTransform rtPapanJujur;
    public CanvasGroup cgPapanJujur;
    public Image imgGelapLampu;
    public Image imgSorotPapan;

    [Header("Kotak Dialog & Narasi")]
    public GameObject kotakPembicara;
    public Image bgKotakPembicara;
    public TMP_Text teksPembicara;
    public TMP_Text teksDialog;
    public TMP_Text teksJudulBab;
    public TMP_Text teksPetunjukTap;

    [Header("Panel Penutup")]
    public GameObject panelAkhir;
    public CanvasGroup cgPanelAkhir;
    public TMP_Text teksRingkasanAkhir;
    public Button tombolCobaLagi;
    public Button tombolMenuUtama;

    [Header("Kontrol & Transisi")]
    public Button tapArea;
    public Button tombolLewati;
    public CanvasGroup fadeLayar;

    [Header("Pengaturan Animasi")]
    public float kecepatanKetik = 36f;
    public float durasiFade = 0.5f;

    readonly Color32 warnaPembicaraTv = new Color32(61, 82, 99, 255);
    readonly Color32 warnaPembicaraBarista = new Color32(94, 71, 56, 255);

    int langkah = -1;
    bool mengetik;
    bool lewatiKetik;
    bool sibuk;
    bool selesaiCutscene;

    Vector2 posAwalBarista;
    Vector3 skalaTargetLatar = new Vector3(1.04f, 1.04f, 1f);
    Coroutine korutinLangkah;

    void Start()
    {
        Time.timeScale = 1f;
        AchievementManager.Buka("bad_ending");

        if (rtBarista != null) posAwalBarista = rtBarista.anchoredPosition;
        if (latarRect != null) skalaTargetLatar = latarRect.localScale;

        SiapkanKondisiAwal();

        if (tapArea != null)
        {
            tapArea.onClick.RemoveAllListeners();
            tapArea.onClick.AddListener(LanjutTap);
        }

        if (tombolLewati != null)
        {
            tombolLewati.onClick.RemoveAllListeners();
            tombolLewati.onClick.AddListener(LewatiKeAkhir);
        }

        if (tombolCobaLagi != null)
        {
            tombolCobaLagi.onClick.RemoveAllListeners();
            tombolCobaLagi.onClick.AddListener(CobaLagi);
        }

        if (tombolMenuUtama != null)
        {
            tombolMenuUtama.onClick.RemoveAllListeners();
            tombolMenuUtama.onClick.AddListener(KeMenuUtama);
        }

        StartCoroutine(MulaiCutscene());
    }

    void Update()
    {
        float waktu = Time.time;

        if (rtBarista != null && rtBarista.gameObject.activeInHierarchy)
        {
            float napas = Mathf.Sin(waktu * 1.4f);
            rtBarista.anchoredPosition = posAwalBarista + new Vector2(0f, napas * 2.5f);
        }

        if (latarRect != null)
        {
            latarRect.localScale = Vector3.Lerp(latarRect.localScale, skalaTargetLatar, Time.deltaTime * 2f);
        }

        if (teksPetunjukTap != null && teksPetunjukTap.gameObject.activeSelf)
        {
            var c = teksPetunjukTap.color;
            c.a = Mathf.Lerp(0.32f, 0.95f, (Mathf.Sin(waktu * 3f) + 1f) * 0.5f);
            teksPetunjukTap.color = c;
        }

        if (!selesaiCutscene && CekTombolLanjutKeyboard())
        {
            LanjutTap();
        }
    }

    bool CekTombolLanjutKeyboard()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null &&
            (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            return true;
#endif
        return false;
    }

    void SiapkanKondisiAwal()
    {
        if (fadeLayar != null)
        {
            fadeLayar.alpha = 1f;
            fadeLayar.blocksRaycasts = true;
        }

        if (cgBarista != null) cgBarista.alpha = 1f;

        if (rtTvBerita != null) rtTvBerita.gameObject.SetActive(false);
        if (cgTvBerita != null) cgTvBerita.alpha = 0f;

        if (rtPapanJujur != null)
        {
            rtPapanJujur.localScale = Vector3.one;
            rtPapanJujur.gameObject.SetActive(false);
        }
        if (cgPapanJujur != null) cgPapanJujur.alpha = 0f;

        if (imgGelapLampu != null) imgGelapLampu.color = new Color(0.03f, 0.04f, 0.07f, 0f);
        if (imgSorotPapan != null) imgSorotPapan.color = new Color(0.95f, 0.92f, 0.84f, 0f);

        if (panelAkhir != null) panelAkhir.SetActive(false);
        if (cgPanelAkhir != null) cgPanelAkhir.alpha = 0f;

        AturPembicara(null, default);
        if (teksDialog != null) teksDialog.text = "";
        if (teksJudulBab != null) teksJudulBab.text = "BAD ENDING  •  Lampu yang Padam";
        if (teksPetunjukTap != null) teksPetunjukTap.gameObject.SetActive(false);
    }

    IEnumerator MulaiCutscene()
    {
        sibuk = true;
        yield return Fade(0f);
        sibuk = false;
        JalankanLangkah(0);
    }

    void LanjutTap()
    {
        if (selesaiCutscene || sibuk) return;

        if (mengetik)
        {
            lewatiKetik = true;
            return;
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();

        if (langkah < 4)
        {
            JalankanLangkah(langkah + 1);
        }
        else
        {
            StartCoroutine(TampilkanPenutup());
        }
    }

    void JalankanLangkah(int idx)
    {
        if (korutinLangkah != null) StopCoroutine(korutinLangkah);
        langkah = idx;
        korutinLangkah = StartCoroutine(EksekusiLangkah(idx));
    }

    IEnumerator EksekusiLangkah(int idx)
    {
        sibuk = true;
        if (teksPetunjukTap != null) teksPetunjukTap.gameObject.SetActive(false);

        switch (idx)
        {
            case 0:
                // Adegan 1: Latar kedai sepi mendung, kursi terbalik, kasir kosong
                AturPembicara(null, default);
                skalaTargetLatar = new Vector3(1.04f, 1.04f, 1f);
                sibuk = false;
                yield return KetikTeks(
                    "Kedai sepi di bawah langit mendung. Kursi-kursi terbalik di atas meja, dan meja kasir terbentang kosong.");
                break;

            case 1:
                // Adegan 2: Presenter TV (V.O.)
                AturPembicara("PRESENTER TV (V.O.)", warnaPembicaraTv);
                yield return TampilTvBerita(true);
                sibuk = false;
                yield return KetikTeks(
                    "\"...kedai minuman di kawasan ini ditutup sementara setelah sejumlah pelanggan mengeluhkan sakit perut...\"");
                break;

            case 2:
                // Adegan 3: Sorot papan "Minuman jujur, bahan jelas" miring & berdebu
                AturPembicara(null, default);
                StartCoroutine(TampilTvBerita(false));
                skalaTargetLatar = new Vector3(1.11f, 1.11f, 1f);
                yield return SorotPapanBerdebu();
                sibuk = false;
                yield return KetikTeks(
                    "Sorotan mengarah pada papan bertuliskan \u201CMinuman jujur, bahan jelas\u201D yang kini miring dan berdebu.");
                break;

            case 3:
                // Adegan 4: Monolog [NAMA]
                string nama = string.IsNullOrWhiteSpace(namaPemain) ? "Barista" : namaPemain;
                AturPembicara(nama.ToUpperInvariant(), warnaPembicaraBarista);
                sibuk = false;
                yield return KetikTeks(
                    "\"Aku terlalu sering menebak asal-asalan. Satu minuman yang salah, lalu satu lagi... dan orang berhenti datang.\"");
                break;

            case 4:
                // Adegan 5: Menggulung papan, mematikan lampu, layar perlahan menggelap
                AturPembicara(null, default);
                sibuk = false;
                yield return KetikTeks("Papan digulung, sakelar lampu ditekan, dan ruangan perlahan tenggelam dalam gelap.");
                sibuk = true;
                yield return GulungPapanDanMatikanLampu();
                yield return TampilkanPenutup();
                yield break;
        }

        if (teksPetunjukTap != null && !selesaiCutscene)
            teksPetunjukTap.gameObject.SetActive(true);
    }

    IEnumerator TampilTvBerita(bool tampil)
    {
        if (rtTvBerita == null || cgTvBerita == null) yield break;

        if (tampil)
        {
            rtTvBerita.gameObject.SetActive(true);
            rtTvBerita.localScale = new Vector3(0.92f, 0.92f, 1f);
            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.4f);
                cgTvBerita.alpha = k;
                rtTvBerita.localScale = Vector3.Lerp(new Vector3(0.92f, 0.92f, 1f), Vector3.one, k);
                yield return null;
            }
            cgTvBerita.alpha = 1f;
            rtTvBerita.localScale = Vector3.one;
        }
        else
        {
            float t = 0f;
            float awal = cgTvBerita.alpha;
            while (t < 0.3f)
            {
                t += Time.deltaTime;
                cgTvBerita.alpha = Mathf.Lerp(awal, 0f, Mathf.Clamp01(t / 0.3f));
                yield return null;
            }
            cgTvBerita.alpha = 0f;
            rtTvBerita.gameObject.SetActive(false);
        }
    }

    IEnumerator SorotPapanBerdebu()
    {
        if (rtPapanJujur == null) yield break;

        rtPapanJujur.gameObject.SetActive(true);
        rtPapanJujur.localScale = new Vector3(0.85f, 0.85f, 1f);

        float t = 0f;
        const float durasi = 0.55f;
        while (t < durasi)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / durasi));
            if (cgPapanJujur != null) cgPapanJujur.alpha = k;
            rtPapanJujur.localScale = Vector3.Lerp(new Vector3(0.85f, 0.85f, 1f), Vector3.one, k);
            if (imgSorotPapan != null) imgSorotPapan.color = new Color(0.95f, 0.92f, 0.84f, k * 0.28f);
            yield return null;
        }

        if (cgPapanJujur != null) cgPapanJujur.alpha = 1f;
        rtPapanJujur.localScale = Vector3.one;
    }

    IEnumerator GulungPapanDanMatikanLampu()
    {
        if (teksPetunjukTap != null) teksPetunjukTap.gameObject.SetActive(false);

        // 1. Papan digulung menyusut lalu menghilang
        if (rtPapanJujur != null && rtPapanJujur.gameObject.activeSelf)
        {
            float t = 0f;
            const float durGulung = 0.65f;
            Vector3 skalaAwal = rtPapanJujur.localScale;
            while (t < durGulung)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / durGulung));
                rtPapanJujur.localScale = new Vector3(skalaAwal.x, Mathf.Lerp(skalaAwal.y, 0.06f, k), 1f);
                if (cgPapanJujur != null) cgPapanJujur.alpha = 1f - k;
                if (imgSorotPapan != null) imgSorotPapan.color = new Color(0.95f, 0.92f, 0.84f, (1f - k) * 0.28f);
                yield return null;
            }
            rtPapanJujur.gameObject.SetActive(false);
        }

        // 2. Matikan lampu (bunyi klik sakelar + kedip singkat lalu ruangan gelap)
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        if (imgGelapLampu != null)
        {
            imgGelapLampu.color = new Color(0.03f, 0.04f, 0.07f, 0.55f);
            yield return new WaitForSeconds(0.12f);
            imgGelapLampu.color = new Color(0.03f, 0.04f, 0.07f, 0.25f);
            yield return new WaitForSeconds(0.08f);

            float t = 0f;
            const float durGelap = 1.15f;
            while (t < durGelap)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / durGelap));
                imgGelapLampu.color = new Color(0.02f, 0.03f, 0.05f, Mathf.Lerp(0.25f, 0.88f, k));
                if (cgBarista != null) cgBarista.alpha = Mathf.Lerp(1f, 0.35f, k);
                yield return null;
            }
            imgGelapLampu.color = new Color(0.02f, 0.03f, 0.05f, 0.88f);
        }

        yield return new WaitForSeconds(0.35f);
    }

    IEnumerator TampilkanPenutup()
    {
        if (selesaiCutscene) yield break;
        selesaiCutscene = true;
        sibuk = true;

        if (teksPetunjukTap != null) teksPetunjukTap.gameObject.SetActive(false);
        if (tombolLewati != null) tombolLewati.gameObject.SetActive(false);

        if (teksRingkasanAkhir != null)
        {
            string alasan = AlurBadEnding.AdaData
                ? AlurBadEnding.Alasan
                : "Kedai ditutup sementara setelah kehilangan kepercayaan pelanggan.";
            int hari = AlurBadEnding.AdaData ? AlurBadEnding.Hari : 1;
            int rep = Mathf.RoundToInt(AlurBadEnding.AdaData ? AlurBadEnding.Reputasi : 0f);
            int kes = Mathf.RoundToInt(AlurBadEnding.AdaData ? AlurBadEnding.Kesehatan : 0f);

            teksRingkasanAkhir.text =
                $"<color=#9E3328><b>{alasan}</b></color>\n\n" +
                $"Hari Tercapai: <b>{hari}</b>   •   Reputasi: <b>{rep}%</b>   •   Kesehatan Toko: <b>{kes}%</b>";
        }

        if (panelAkhir != null) panelAkhir.SetActive(true);
        if (cgPanelAkhir != null)
        {
            cgPanelAkhir.alpha = 0f;
            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                cgPanelAkhir.alpha = Mathf.Clamp01(t / 0.45f);
                yield return null;
            }
            cgPanelAkhir.alpha = 1f;
        }
        sibuk = false;
    }

    public void LewatiKeAkhir()
    {
        if (selesaiCutscene) return;
        StopAllCoroutines();
        mengetik = false;
        sibuk = false;

        if (fadeLayar != null)
        {
            fadeLayar.alpha = 0f;
            fadeLayar.blocksRaycasts = false;
        }
        if (rtTvBerita != null) rtTvBerita.gameObject.SetActive(false);
        if (rtPapanJujur != null) rtPapanJujur.gameObject.SetActive(false);
        if (imgSorotPapan != null) imgSorotPapan.color = new Color(0.95f, 0.92f, 0.84f, 0f);
        if (imgGelapLampu != null) imgGelapLampu.color = new Color(0.02f, 0.03f, 0.05f, 0.88f);
        if (cgBarista != null) cgBarista.alpha = 0.35f;

        AturPembicara(null, default);
        if (teksDialog != null)
        {
            teksDialog.maxVisibleCharacters = int.MaxValue;
            teksDialog.text = "Papan digulung, sakelar lampu ditekan, dan ruangan perlahan tenggelam dalam gelap.";
        }

        StartCoroutine(TampilkanPenutup());
    }

    void CobaLagi()
    {
        if (sibuk) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        SaveSystem.LanjutDariSave = false;
        string tujuan = AlurBadEnding.AdaData ? AlurBadEnding.SceneCobaLagi : "Kasir";
        AlurBadEnding.Reset();
        StartCoroutine(KeluarKeScene(tujuan));
    }

    void KeMenuUtama()
    {
        if (sibuk) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        string menu = AlurBadEnding.AdaData ? AlurBadEnding.SceneMenuUtama : "MainMenu";
        AlurBadEnding.Reset();
        StartCoroutine(KeluarKeScene(menu));
    }

    IEnumerator KeluarKeScene(string namaScene)
    {
        sibuk = true;
        yield return Fade(1f);
        SceneManager.LoadScene(namaScene);
    }

    void AturPembicara(string nama, Color32 warna)
    {
        if (kotakPembicara == null) return;
        bool ada = !string.IsNullOrEmpty(nama);
        kotakPembicara.SetActive(ada);
        if (!ada) return;

        if (teksPembicara != null) teksPembicara.text = nama;
        if (bgKotakPembicara != null) bgKotakPembicara.color = warna;
    }

    IEnumerator KetikTeks(string isi)
    {
        if (teksDialog == null) yield break;

        teksDialog.text = isi;
        teksDialog.maxVisibleCharacters = 0;
        teksDialog.ForceMeshUpdate();
        int total = teksDialog.textInfo.characterCount;

        mengetik = true;
        lewatiKetik = false;
        float jeda = 1f / Mathf.Max(1f, kecepatanKetik);

        for (int i = 1; i <= total && !lewatiKetik; i++)
        {
            teksDialog.maxVisibleCharacters = i;
            yield return new WaitForSeconds(jeda);
        }

        teksDialog.maxVisibleCharacters = int.MaxValue;
        mengetik = false;
    }

    IEnumerator Fade(float target)
    {
        if (fadeLayar == null) yield break;
        fadeLayar.blocksRaycasts = true;
        float awal = fadeLayar.alpha;
        float t = 0f;
        while (t < durasiFade)
        {
            t += Time.deltaTime;
            fadeLayar.alpha = Mathf.Lerp(awal, target, t / Mathf.Max(0.01f, durasiFade));
            yield return null;
        }
        fadeLayar.alpha = target;
        fadeLayar.blocksRaycasts = target > 0.01f;
    }
}
