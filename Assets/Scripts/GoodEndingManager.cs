using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Menyimpan ringkasan progres pemain saat memicu scene Good Ending ("Kedai yang Dipercaya").
/// </summary>
public static class AlurGoodEnding
{
    public static bool AdaData;
    public static int Hari = 7;
    public static float Reputasi = 80f;
    public static float Kesehatan = 80f;
    public static int Bintang = 5;
    public static bool ModeEndless = true;
    public static int Uang = 0;
    public static int Level = 1;
    public static int MinumanTerjual = 0;
    public static string SceneKembali = "Kasir";
    public static string SceneMenuUtama = "MainMenu";

    public static void Catat(int hari, float reputasi, float kesehatan, int bintang, bool modeEndless,
                             string sceneKembali = "Kasir", string sceneMenuUtama = "MainMenu",
                             int uang = 0, int level = 1, int minumanTerjual = 0)
    {
        AdaData = true;
        Hari = hari;
        Reputasi = reputasi;
        Kesehatan = kesehatan;
        Bintang = Mathf.Clamp(bintang, 1, 5);
        ModeEndless = modeEndless;
        Uang = Mathf.Max(0, uang);
        Level = Mathf.Max(1, level);
        MinumanTerjual = Mathf.Max(0, minumanTerjual);
        SceneKembali = string.IsNullOrEmpty(sceneKembali) ? "Kasir" : sceneKembali;
        SceneMenuUtama = string.IsNullOrEmpty(sceneMenuUtama) ? "MainMenu" : sceneMenuUtama;
    }

    public static void Reset()
    {
        AdaData = false;
    }
}

/// <summary>
/// Mengatur alur cutscene GOOD ENDING: "Kedai yang Dipercaya".
/// Adegan:
/// 1. Latar kedai sore hari hangat dengan papan menu penuh & antrean pelanggan.
/// 2. Petugas Dinas Kesehatan masuk membawa map & bingkai sertifikat, lalu menyampaikan pujian.
/// 3. Sertifikat dipasang di dinding dengan sorotan 5 bintang penuh.
/// 4. Monolog refleksi pemilik kedai ([NAMA]).
/// 5. Kartu penutup Good Ending dengan tombol Lanjut Main / Main Lagi & Menu Utama.
/// </summary>
public class GoodEndingManager : MonoBehaviour
{
    [Header("Identitas Pemain")]
    [Tooltip("Nama pemilik kedai yang ditampilkan pada dialog penutup ([NAMA]).")]
    public string namaPemain = "Barista";

    [Header("Elemen Visual Adegan")]
    public RectTransform latarRect;
    public RectTransform rtBarista;
    public CanvasGroup cgBarista;
    public RectTransform rtPetugasDinkes;
    public CanvasGroup cgPetugasDinkes;
    public RectTransform rtSertifikatTangan;
    public RectTransform rtSertifikatDinding;
    public CanvasGroup cgSertifikatDinding;
    public RectTransform rtKilauSertifikat;
    public GameObject barBintangLimaObj;
    public Image[] ikonBintang;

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
    public TMP_Text teksStatHari;
    public TMP_Text teksStatMinuman;
    public TMP_Text teksStatUang;
    public TMP_Text teksStatLevel;
    public TMP_Text teksTombolLanjut;
    public Button tombolLanjut;
    public Button tombolMenuUtama;

    [Header("Kontrol & Transisi")]
    public Button tapArea;
    public Button tombolLewati;
    public CanvasGroup fadeLayar;

    [Header("Pengaturan Animasi")]
    public float kecepatanKetik = 38f;
    public float durasiFade = 0.45f;

    readonly Color32 warnaPembicaraDinkes = new Color32(46, 125, 79, 255);
    readonly Color32 warnaPembicaraBarista = new Color32(184, 107, 43, 255);

    int langkah = -1;
    bool mengetik;
    bool lewatiKetik;
    bool sibuk;
    bool selesaiCutscene;

    Vector2 posAwalBarista;
    Vector2 posTargetPetugas = new Vector2(-330f, -20f);
    Vector2 posAwalLuarPetugas = new Vector2(-1080f, -20f);
    Vector3 skalaAwalLatar = Vector3.one;

    Coroutine korutinLangkah;

    void Start()
    {
        Time.timeScale = 1f;
        AchievementManager.Buka("good_ending");

        if (rtBarista != null) posAwalBarista = rtBarista.anchoredPosition;
        if (latarRect != null) skalaAwalLatar = latarRect.localScale;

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

        if (tombolLanjut != null)
        {
            tombolLanjut.onClick.RemoveAllListeners();
            tombolLanjut.onClick.AddListener(AksiLanjutMain);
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
        // Animasi pernapasan halus karakter & efek cahaya sore
        float waktu = Time.time;

        if (rtBarista != null && rtBarista.gameObject.activeInHierarchy)
        {
            float napas = Mathf.Sin(waktu * 2.1f);
            rtBarista.anchoredPosition = posAwalBarista + new Vector2(0f, napas * 3.5f);
        }

        if (rtPetugasDinkes != null && rtPetugasDinkes.gameObject.activeInHierarchy && langkah >= 1 && !sibuk)
        {
            float napasDinkes = Mathf.Sin(waktu * 2.4f + 1.1f);
            rtPetugasDinkes.anchoredPosition = posTargetPetugas + new Vector2(0f, napasDinkes * 3f);
        }

        if (rtKilauSertifikat != null && rtKilauSertifikat.gameObject.activeInHierarchy)
        {
            rtKilauSertifikat.Rotate(0f, 0f, -14f * Time.deltaTime);
        }

        if (latarRect != null)
        {
            float zoom = 1f + (Mathf.Sin(waktu * 0.25f) + 1f) * 0.012f;
            latarRect.localScale = skalaAwalLatar * zoom;
        }

        if (teksPetunjukTap != null && teksPetunjukTap.gameObject.activeSelf)
        {
            var c = teksPetunjukTap.color;
            c.a = Mathf.Lerp(0.35f, 1f, (Mathf.Sin(waktu * 3.5f) + 1f) * 0.5f);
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
        if (cgPetugasDinkes != null) cgPetugasDinkes.alpha = 0f;
        if (rtPetugasDinkes != null) rtPetugasDinkes.anchoredPosition = posAwalLuarPetugas;
        if (rtSertifikatTangan != null) rtSertifikatTangan.gameObject.SetActive(true);

        if (cgSertifikatDinding != null) cgSertifikatDinding.alpha = 0f;
        if (rtSertifikatDinding != null)
        {
            rtSertifikatDinding.localScale = Vector3.zero;
            rtSertifikatDinding.gameObject.SetActive(false);
        }
        if (rtKilauSertifikat != null) rtKilauSertifikat.gameObject.SetActive(false);

        if (barBintangLimaObj != null) barBintangLimaObj.SetActive(false);
        if (ikonBintang != null)
        {
            foreach (var b in ikonBintang)
            {
                if (b != null) b.rectTransform.localScale = Vector3.zero;
            }
        }

        if (panelAkhir != null) panelAkhir.SetActive(false);
        if (cgPanelAkhir != null) cgPanelAkhir.alpha = 0f;

        AturPembicara(null, default);
        if (teksDialog != null) teksDialog.text = "";
        if (teksJudulBab != null) teksJudulBab.text = "GOOD ENDING  •  Kedai yang Dipercaya";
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

        if (langkah < 3)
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
                // Adegan 1: Latar sore hangat, papan menu penuh, antrean pelanggan
                AturPembicara(null, default);
                sibuk = false;
                yield return KetikTeks(
                    "Sore hari di kedai terasa hangat. Papan menu terisi penuh, dan antrean pelanggan memanjang hingga ke luar.");
                break;

            case 1:
                // Adegan 2: Petugas Dinas Kesehatan masuk membawa map dan bingkai sertifikat
                AturPembicara("PETUGAS DINKES", warnaPembicaraDinkes);
                yield return MasukPetugasDinkes();
                sibuk = false;
                yield return KetikTeks(
                    "\u201CSelama ini kami memperhatikan kedai ini. Bahannya jelas, takarannya tepat, dan pelanggannya pulang dengan sehat. Kami ingin kedai ini menjadi contoh bagi warga kota.\u201D");
                break;

            case 2:
                // Adegan 3: Sertifikat dipasang di dinding + Layar menampilkan ★★★★★
                AturPembicara(null, default);
                if (rtSertifikatTangan != null) rtSertifikatTangan.gameObject.SetActive(false);
                yield return PasangSertifikatDanBintang();
                sibuk = false;
                yield return KetikTeks(
                    "Sertifikat Kedai Sehat terpasang di dinding. Lima bintang penuh bersinar di atas kedai.");
                break;

            case 3:
                // Adegan 4: Monolog refleksi [NAMA]
                string nama = string.IsNullOrWhiteSpace(namaPemain) ? "Barista" : namaPemain;
                AturPembicara(nama.ToUpperInvariant(), warnaPembicaraBarista);
                if (rtBarista != null) StartCoroutine(PopTransform(rtBarista, Vector3.one, 1.07f, 0.3f));
                sibuk = false;
                yield return KetikTeks(
                    "\u201CDulu aku hanya ingin tidak ada lagi yang sakit karena minuman. Ternyata, kalau dibuat dengan jujur, minuman bisa membuat orang percaya lagi.\u201D");
                break;
        }

        if (teksPetunjukTap != null && !selesaiCutscene)
            teksPetunjukTap.gameObject.SetActive(true);
    }

    IEnumerator MasukPetugasDinkes()
    {
        if (rtPetugasDinkes == null) yield break;

        if (cgPetugasDinkes != null) cgPetugasDinkes.alpha = 0f;
        rtPetugasDinkes.anchoredPosition = posAwalLuarPetugas;

        const float durasi = 0.75f;
        float t = 0f;
        while (t < durasi)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / durasi));
            rtPetugasDinkes.anchoredPosition = Vector2.Lerp(posAwalLuarPetugas, posTargetPetugas, k);
            if (cgPetugasDinkes != null) cgPetugasDinkes.alpha = k;
            yield return null;
        }

        rtPetugasDinkes.anchoredPosition = posTargetPetugas;
        if (cgPetugasDinkes != null) cgPetugasDinkes.alpha = 1f;
    }

    IEnumerator PasangSertifikatDanBintang()
    {
        if (rtKilauSertifikat != null) rtKilauSertifikat.gameObject.SetActive(true);

        if (rtSertifikatDinding != null)
        {
            rtSertifikatDinding.gameObject.SetActive(true);
            if (cgSertifikatDinding != null) cgSertifikatDinding.alpha = 1f;
            yield return PopEaseOutBack(rtSertifikatDinding, 0.5f);
        }

        if (barBintangLimaObj != null) barBintangLimaObj.SetActive(true);

        if (ikonBintang != null)
        {
            for (int i = 0; i < ikonBintang.Length; i++)
            {
                if (ikonBintang[i] == null) continue;
                StartCoroutine(PopEaseOutBack(ikonBintang[i].rectTransform, 0.28f));
                if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
                yield return new WaitForSeconds(0.14f);
            }
        }
    }

    IEnumerator TampilkanPenutup()
    {
        if (selesaiCutscene) yield break;
        selesaiCutscene = true;
        sibuk = true;

        if (teksPetunjukTap != null) teksPetunjukTap.gameObject.SetActive(false);
        if (tombolLewati != null) tombolLewati.gameObject.SetActive(false);

        int hari = AlurGoodEnding.AdaData ? AlurGoodEnding.Hari : 7;
        int rep = Mathf.RoundToInt(AlurGoodEnding.AdaData ? AlurGoodEnding.Reputasi : 85f);
        int kes = Mathf.RoundToInt(AlurGoodEnding.AdaData ? AlurGoodEnding.Kesehatan : 85f);
        int uang = AlurGoodEnding.AdaData ? AlurGoodEnding.Uang : 0;
        int lvl = AlurGoodEnding.AdaData ? AlurGoodEnding.Level : 1;
        int terjual = AlurGoodEnding.AdaData ? AlurGoodEnding.MinumanTerjual : 0;
        int bintang = AlurGoodEnding.AdaData ? AlurGoodEnding.Bintang : 5;

        if (teksRingkasanAkhir != null)
        {
            teksRingkasanAkhir.text =
                $"Reputasi: <b>{rep}%</b>   •   Kesehatan Toko: <b>{kes}%</b>\n" +
                "<color=#2E7D4F><b>Sertifikat Kedai Sehat & Rating 5/5 Bintang Diraih!</b></color>";
        }

        if (teksStatHari != null) teksStatHari.text = $"{hari} Hari";
        if (teksStatMinuman != null) teksStatMinuman.text = $"{terjual} Gelas";
        if (teksStatUang != null) teksStatUang.text = $"Rp {uang:N0}".Replace(',', '.');
        if (teksStatLevel != null) teksStatLevel.text = $"Lv. {lvl} ({bintang}★)";

        if (teksTombolLanjut != null)
        {
            bool endless = !AlurGoodEnding.AdaData || AlurGoodEnding.ModeEndless;
            teksTombolLanjut.text = endless ? "Lanjut Main" : "Main Lagi";
        }

        if (panelAkhir != null) panelAkhir.SetActive(true);
        if (cgPanelAkhir != null)
        {
            cgPanelAkhir.alpha = 0f;
            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.deltaTime;
                cgPanelAkhir.alpha = Mathf.Clamp01(t / 0.4f);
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
        if (rtPetugasDinkes != null) rtPetugasDinkes.anchoredPosition = posTargetPetugas;
        if (cgPetugasDinkes != null) cgPetugasDinkes.alpha = 1f;
        if (rtSertifikatTangan != null) rtSertifikatTangan.gameObject.SetActive(false);
        if (rtKilauSertifikat != null) rtKilauSertifikat.gameObject.SetActive(true);
        if (rtSertifikatDinding != null)
        {
            rtSertifikatDinding.gameObject.SetActive(true);
            rtSertifikatDinding.localScale = Vector3.one;
        }
        if (cgSertifikatDinding != null) cgSertifikatDinding.alpha = 1f;
        if (barBintangLimaObj != null) barBintangLimaObj.SetActive(true);
        if (ikonBintang != null)
        {
            foreach (var b in ikonBintang)
            {
                if (b != null) b.rectTransform.localScale = Vector3.one;
            }
        }

        string nama = string.IsNullOrWhiteSpace(namaPemain) ? "Barista" : namaPemain;
        AturPembicara(nama.ToUpperInvariant(), warnaPembicaraBarista);
        if (teksDialog != null)
        {
            teksDialog.maxVisibleCharacters = int.MaxValue;
            teksDialog.text =
                "\u201CDulu aku hanya ingin tidak ada lagi yang sakit karena minuman. Ternyata, kalau dibuat dengan jujur, minuman bisa membuat orang percaya lagi.\u201D";
        }

        StartCoroutine(TampilkanPenutup());
    }

    void AksiLanjutMain()
    {
        if (sibuk) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();

        bool endless = !AlurGoodEnding.AdaData || AlurGoodEnding.ModeEndless;
        SaveSystem.LanjutDariSave = endless && SaveSystem.Ada();

        string tujuan = AlurGoodEnding.AdaData ? AlurGoodEnding.SceneKembali : "Kasir";
        AlurGoodEnding.Reset();
        StartCoroutine(KeluarKeScene(tujuan));
    }

    void KeMenuUtama()
    {
        if (sibuk) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        string menu = AlurGoodEnding.AdaData ? AlurGoodEnding.SceneMenuUtama : "MainMenu";
        AlurGoodEnding.Reset();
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

    IEnumerator PopEaseOutBack(RectTransform rt, float durasi)
    {
        if (rt == null) yield break;
        rt.localScale = Vector3.zero;
        float t = 0f;
        while (t < durasi)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / durasi) - 1f;
            float s = 1f + 2.70158f * k * k * k + 1.70158f * k * k;
            rt.localScale = Vector3.one * s;
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    IEnumerator PopTransform(RectTransform rt, Vector3 dasar, float puncak, float durasi)
    {
        if (rt == null) yield break;
        float t = 0f;
        while (t < durasi)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / durasi);
            float s = 1f + Mathf.Sin(k * Mathf.PI) * (puncak - 1f);
            rt.localScale = dasar * s;
            yield return null;
        }
        rt.localScale = dasar;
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
