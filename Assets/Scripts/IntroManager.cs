using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>Status "intro sudah pernah dilihat" (disimpan di PlayerPrefs).</summary>
public static class StatusIntro
{
    const string Kunci = "DW_intro_dilihat";

    public static bool SudahDilihat { get { return PlayerPrefs.GetInt(Kunci, 0) == 1; } }

    public static void Tandai()
    {
        PlayerPrefs.SetInt(Kunci, 1);
        PlayerPrefs.Save();
    }

    public static void Reset() { PlayerPrefs.DeleteKey(Kunci); }
}

/// <summary>
/// Pintu masuk untuk memulai game BARU lewat intro. Panggil dari MainMenu / PanelLoadGame
/// sebagai pengganti SceneManager.LoadScene(...) saat pemain memulai permainan baru.
/// Kalau scene Intro belum ada di Build Profiles, langsung masuk ke scene tujuan.
/// </summary>
public static class AlurIntro
{
    // Scene yang dimuat setelah intro selesai (diisi oleh Mulai)
    public static string SceneTujuan;

    public static void Mulai(string sceneTujuan, string sceneIntro = "Intro")
    {
        SaveSystem.LanjutDariSave = false;

        if (Application.CanStreamedLevelBeLoaded(sceneIntro))
        {
            SceneTujuan = sceneTujuan;
            SceneManager.LoadScene(sceneIntro);
        }
        else
        {
            Debug.LogWarning("AlurIntro: scene '" + sceneIntro + "' belum ada di Build Profiles, langsung masuk game.");
            SceneManager.LoadScene(sceneTujuan);
        }
    }
}

[System.Serializable]
public class PanelIntro
{
    public GameObject panel;
    public TMP_Text teks;                 // boleh kosong kalau panel tanpa teks
    [TextArea(2, 5)] public string isi;   // teks yang diketik pelan-pelan

    [Tooltip("Centang di Panel 4: lanjut lewat tombol 'Ya, ayo mulai!'.")]
    public bool lanjutLewatTombol;

    [Tooltip("Centang di Panel 5: setelah jeda, otomatis masuk ke game.")]
    public bool otomatisLanjut;
    public float jedaOtomatis = 1.8f;

    [Tooltip("Opsional: objek yang 'membal' (pop) saat panel muncul, misalnya papan BUKA.")]
    public RectTransform popSaatMasuk;
}

/// <summary>
/// Mengatur scene Intro: 5 panel dengan fade, teks diketik pelan, klik/tap untuk lanjut,
/// tombol Lewati, lalu pindah ke scene Game (Hari 1).
/// </summary>
public class IntroManager : MonoBehaviour
{
    [Header("Panel (urut dari Panel 1)")]
    public PanelIntro[] panel;

    [Header("Kontrol")]
    [Tooltip("Button transparan layar penuh, di atas semua panel.")]
    public Button tapArea;
    [Tooltip("Tombol 'Ya, ayo mulai!' (taruh SETELAH TapArea di hierarchy).")]
    public Button tombolMulai;
    public Button tombolLewati;
    [Tooltip("CanvasGroup pada Image hitam layar penuh.")]
    public CanvasGroup fade;

    [Header("Pengaturan")]
    [Tooltip("Cadangan: dipakai kalau Intro dibuka langsung (tanpa lewat AlurIntro.Mulai).")]
    public string namaSceneGame = "Game";
    public float kecepatanKetik = 40f;   // huruf per detik
    public float durasiFade = 0.35f;
    [Tooltip("Kalau dicentang, intro langsung dilewati bagi pemain yang sudah pernah melihatnya.")]
    public bool otomatisLewatJikaSudahDilihat = false;

    [Header("Video Intro (Opsional - Opsi 1)")]
    [Tooltip("Masukkan file video .mp4 jika ingin intro memutar video.")]
    public VideoClip videoIntro;
    public bool gunakanVideoJikaAda = true;
    [Tooltip("Waktu (detik) saat video berhenti sebentar menunggu tap pemain (akhir teks Adegan 1, 3, 4).")]
    public float[] jedaTeksVideo = { 3.7f, 10.7f, 14.7f };
    [Tooltip("Waktu (detik) tujuan lompatan ke adegan berikutnya setelah tap.")]
    public float[] tujuanLompatVideo = { 4.0f, 11.0f, 15.0f };

    [Header("Animasi & Indikator")]
    public bool aktifkanAnimasiOtomatis = true;
    public bool tampilkanPetunjukTap = true;
    public TMP_FontAsset fontPetunjukTap;

    int indeks = -1;
    bool sibuk, mengetik, lewatiKetik, selesai;
    TMP_Text teksPetunjukTap;
    Coroutine korutinAnimasiPanel;
    Coroutine korutinDenyutTombol;
    VideoPlayer videoPlayer;
    RenderTexture renderTextureVideo;
    bool modeVideoAktif;
    bool videoMenungguTap;
    int indeksJedaVideo;
    readonly Dictionary<RectTransform, Vector2> posisiAsli = new Dictionary<RectTransform, Vector2>();
    readonly Dictionary<RectTransform, Vector3> skalaAsli = new Dictionary<RectTransform, Vector3>();

    void Start()
    {
        if (panel == null || panel.Length == 0)
        {
            Debug.LogError("IntroManager: daftar Panel kosong, langsung ke game.");
            SceneManager.LoadScene(SceneTujuanAkhir());
            return;
        }

        fade.alpha = 1f;
        foreach (var p in panel) p.panel.SetActive(false);
        tombolMulai.gameObject.SetActive(false);

        if (otomatisLewatJikaSudahDilihat && StatusIntro.SudahDilihat)
        {
            Selesai();
            return;
        }

        tapArea.onClick.AddListener(Lanjut);
        tombolMulai.onClick.AddListener(MajuDariTombol);
        if (tombolLewati != null) tombolLewati.onClick.AddListener(Selesai);

        SiapkanPetunjukTap();

        if (gunakanVideoJikaAda && videoIntro != null)
        {
            StartCoroutine(PutarVideoIntro());
            return;
        }

        StartCoroutine(PindahPanel(0));
    }

    IEnumerator PutarVideoIntro()
    {
        modeVideoAktif = true;
        indeksJedaVideo = 0;
        videoMenungguTap = false;

        var parent = fade != null ? fade.transform.parent : transform;
        var objVideo = new GameObject("LayarVideoIntro", typeof(RectTransform));
        objVideo.transform.SetParent(parent, false);
        objVideo.layer = parent.gameObject.layer;

        // Taruh di paling belakang (di bawah TapArea, PetunjukTap, TombolLewati, dan Fade)
        objVideo.transform.SetAsFirstSibling();

        if (tapArea != null)
        {
            tapArea.gameObject.SetActive(true);
            tapArea.transform.SetAsLastSibling();
        }
        if (teksPetunjukTap != null)
            teksPetunjukTap.transform.SetAsLastSibling();
        if (tombolLewati != null)
        {
            tombolLewati.gameObject.SetActive(true);
            tombolLewati.transform.SetAsLastSibling();
        }
        if (fade != null)
            fade.transform.SetAsLastSibling();

        var rt = objVideo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var rawImage = objVideo.AddComponent<RawImage>();
        rawImage.color = Color.white;
        rawImage.raycastTarget = false;

        int w = videoIntro.width > 0 ? (int)videoIntro.width : 1920;
        int h = videoIntro.height > 0 ? (int)videoIntro.height : 1080;
        renderTextureVideo = new RenderTexture(w, h, 0);
        rawImage.texture = renderTextureVideo;

        videoPlayer = gameObject.AddComponent<VideoPlayer>();
        videoPlayer.playOnAwake = false;
        videoPlayer.clip = videoIntro;
        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = renderTextureVideo;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
        videoPlayer.loopPointReached += _ => Selesai();

        videoPlayer.Prepare();
        while (!videoPlayer.isPrepared)
            yield return null;

        videoPlayer.Play();
        yield return Fade(0f);

        // Pantau titik jeda di akhir teks agar menunggu tap pemain
        while (!selesai && videoPlayer != null)
        {
            if (!videoMenungguTap &&
                jedaTeksVideo != null &&
                indeksJedaVideo < jedaTeksVideo.Length &&
                videoPlayer.time >= jedaTeksVideo[indeksJedaVideo])
            {
                videoPlayer.Pause();
                videoMenungguTap = true;
                AturPetunjukTap(true);
            }
            yield return null;
        }
    }

    void OnDestroy()
    {
        if (renderTextureVideo != null)
        {
            renderTextureVideo.Release();
            Destroy(renderTextureVideo);
            renderTextureVideo = null;
        }
    }

    // Dipanggil TapArea
    public void Lanjut()
    {
        if (sibuk || selesai) return;

        if (modeVideoAktif && videoPlayer != null)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
            AturPetunjukTap(false);
            videoMenungguTap = false;

            if (tujuanLompatVideo != null && indeksJedaVideo < tujuanLompatVideo.Length)
            {
                videoPlayer.time = tujuanLompatVideo[indeksJedaVideo];
                indeksJedaVideo++;
                videoPlayer.Play();
            }
            else
            {
                Selesai();
            }
            return;
        }

        // Tap saat teks masih diketik: tampilkan semuanya dulu
        if (mengetik) { lewatiKetik = true; return; }

        var p = panel[indeks];
        if (p.lanjutLewatTombol || p.otomatisLanjut) return;

        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();

        if (indeks + 1 >= panel.Length) Selesai();
        else StartCoroutine(PindahPanel(indeks + 1));
    }

    // Tombol "Ya, ayo mulai!" -> panel berikutnya (Panel 5)
    void MajuDariTombol()
    {
        if (sibuk || selesai) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        if (indeks + 1 >= panel.Length) Selesai();
        else StartCoroutine(PindahPanel(indeks + 1));
    }

    // Tombol "Lewati", akhir panel terakhir, atau otomatis
    public void Selesai()
    {
        if (selesai) return;
        selesai = true;
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        AturPetunjukTap(false);
        StatusIntro.Tandai();
        StopAllCoroutines();
        StartCoroutine(KeluarKeGame());
    }

    IEnumerator PindahPanel(int baru)
    {
        sibuk = true;
        AturPetunjukTap(false);
        if (korutinDenyutTombol != null) { StopCoroutine(korutinDenyutTombol); korutinDenyutTombol = null; }
        tombolMulai.gameObject.SetActive(false);

        if (indeks >= 0)
        {
            yield return Fade(1f);
            if (korutinAnimasiPanel != null) { StopCoroutine(korutinAnimasiPanel); korutinAnimasiPanel = null; }
            panel[indeks].panel.SetActive(false);
        }

        indeks = baru;
        var p = panel[indeks];
        p.panel.SetActive(true);
        if (p.teks != null) p.teks.text = "";

        SiapkanPosisiAwalPanel(p.panel);
        if (aktifkanAnimasiOtomatis)
        {
            korutinAnimasiPanel = StartCoroutine(AnimasiPanelHidup(p.panel));
        }

        yield return Fade(0f);
        sibuk = false;

        if (p.popSaatMasuk != null) StartCoroutine(Pop(p.popSaatMasuk));

        yield return Ketik(p);

        if (p.lanjutLewatTombol)
        {
            tombolMulai.gameObject.SetActive(true);
            korutinDenyutTombol = StartCoroutine(PopDanDenyutTombol(tombolMulai.GetComponent<RectTransform>()));
        }
        else if (p.otomatisLanjut)
        {
            yield return new WaitForSeconds(p.jedaOtomatis);
            Selesai();
        }
        else
        {
            AturPetunjukTap(true);
        }
    }

    IEnumerator Ketik(PanelIntro p)
    {
        if (p.teks == null || string.IsNullOrEmpty(p.isi)) yield break;

        p.teks.text = p.isi;
        p.teks.maxVisibleCharacters = 0;
        p.teks.ForceMeshUpdate();
        int total = p.teks.textInfo.characterCount;

        mengetik = true;
        lewatiKetik = false;
        float jeda = 1f / Mathf.Max(1f, kecepatanKetik);

        for (int i = 1; i <= total && !lewatiKetik; i++)
        {
            p.teks.maxVisibleCharacters = i;
            yield return new WaitForSeconds(jeda);
        }

        p.teks.maxVisibleCharacters = int.MaxValue;
        mengetik = false;
    }

    // Efek membal (ease-out back) untuk papan BUKA
    IEnumerator Pop(RectTransform rt)
    {
        const float durasi = 0.45f;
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

    string SceneTujuanAkhir()
    {
        string tujuan = string.IsNullOrEmpty(AlurIntro.SceneTujuan) ? namaSceneGame : AlurIntro.SceneTujuan;
        AlurIntro.SceneTujuan = null;
        return tujuan;
    }

    IEnumerator KeluarKeGame()
    {
        sibuk = true;
        yield return Fade(1f);
        SceneManager.LoadScene(SceneTujuanAkhir());
    }

    IEnumerator Fade(float target)
    {
        fade.blocksRaycasts = true;
        float awal = fade.alpha;
        float t = 0f;
        while (t < durasiFade)
        {
            t += Time.deltaTime;
            fade.alpha = Mathf.Lerp(awal, target, t / durasiFade);
            yield return null;
        }
        fade.alpha = target;
        fade.blocksRaycasts = target > 0.01f;
    }

    // =====================================================================
    //  Animasi Tambahan & Indikator Tap
    // =====================================================================
    void SiapkanPetunjukTap()
    {
        if (!tampilkanPetunjukTap || tapArea == null) return;

        var parent = tapArea.transform.parent;
        if (parent == null) return;

        var go = new GameObject("PetunjukTapLanjut", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = parent.gameObject.layer;

        // Taruh tepat di bawah tombolMulai/fade agar tetap terlihat jelas
        int idxTap = tapArea.transform.GetSiblingIndex();
        go.transform.SetSiblingIndex(idxTap + 1);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-36f, 24f);
        rt.sizeDelta = new Vector2(420f, 44f);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (fontPetunjukTap != null) tmp.font = fontPetunjukTap;
        tmp.text = "Ketuk layar untuk lanjut >>";
        tmp.fontSize = 24f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.BottomRight;
        tmp.color = new Color32(255, 246, 224, 255);
        tmp.outlineWidth = 0.24f;
        tmp.outlineColor = new Color32(42, 22, 10, 255);
        tmp.raycastTarget = false;

        teksPetunjukTap = tmp;
        teksPetunjukTap.gameObject.SetActive(false);
    }

    void AturPetunjukTap(bool aktif)
    {
        if (teksPetunjukTap != null)
            teksPetunjukTap.gameObject.SetActive(aktif);
    }

    void Update()
    {
        if (teksPetunjukTap != null && teksPetunjukTap.gameObject.activeSelf)
        {
            var c = teksPetunjukTap.color;
            c.a = Mathf.Lerp(0.35f, 1f, (Mathf.Sin(Time.time * 3.5f) + 1f) * 0.5f);
            teksPetunjukTap.color = c;
        }
    }

    void CatatTransformAwal(RectTransform rt)
    {
        if (rt == null) return;
        if (!posisiAsli.ContainsKey(rt)) posisiAsli[rt] = rt.anchoredPosition;
        if (!skalaAsli.ContainsKey(rt)) skalaAsli[rt] = rt.localScale;
    }

    void SiapkanPosisiAwalPanel(GameObject panelObj)
    {
        if (panelObj == null) return;
        var rtPanel = panelObj.GetComponent<RectTransform>();
        CatatTransformAwal(rtPanel);
        if (rtPanel != null) rtPanel.localScale = skalaAsli[rtPanel];

        foreach (var nama in new[] { "Barista", "Kedai", "TV", "KotakBerita" })
        {
            var t = CariAnakRekursif(panelObj.transform, nama);
            if (t is RectTransform rt) CatatTransformAwal(rt);
        }
    }

    IEnumerator AnimasiPanelHidup(GameObject panelObj)
    {
        if (panelObj == null) yield break;

        var rtPanel = panelObj.GetComponent<RectTransform>();
        var rtBarista = CariAnakRekursif(panelObj.transform, "Barista") as RectTransform;
        var rtKedai = CariAnakRekursif(panelObj.transform, "Kedai") as RectTransform;
        var rtTV = CariAnakRekursif(panelObj.transform, "TV") as RectTransform;
        var rtBerita = CariAnakRekursif(panelObj.transform, "KotakBerita") as RectTransform;

        // Fase 1: Animasi masuk (0.55 detik)
        float durasiMasuk = 0.55f;
        float t = 0f;
        while (t < durasiMasuk)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / durasiMasuk);
            float ease = 1f - Mathf.Pow(1f - k, 3f);

            if (rtBarista != null && posisiAsli.ContainsKey(rtBarista))
                rtBarista.anchoredPosition = posisiAsli[rtBarista] + new Vector2(0f, Mathf.Lerp(-45f, 0f, ease));

            if (rtKedai != null && posisiAsli.ContainsKey(rtKedai))
                rtKedai.anchoredPosition = posisiAsli[rtKedai] + new Vector2(0f, Mathf.Lerp(-24f, 0f, ease));

            if (rtTV != null && skalaAsli.ContainsKey(rtTV))
                rtTV.localScale = skalaAsli[rtTV] * Mathf.Lerp(0.90f, 1f, ease);

            if (rtBerita != null && skalaAsli.ContainsKey(rtBerita))
                rtBerita.localScale = skalaAsli[rtBerita] * Mathf.Lerp(0.88f, 1f, ease);

            yield return null;
        }

        if (rtBarista != null && posisiAsli.ContainsKey(rtBarista)) rtBarista.anchoredPosition = posisiAsli[rtBarista];
        if (rtKedai != null && posisiAsli.ContainsKey(rtKedai)) rtKedai.anchoredPosition = posisiAsli[rtKedai];
        if (rtTV != null && skalaAsli.ContainsKey(rtTV)) rtTV.localScale = skalaAsli[rtTV];
        if (rtBerita != null && skalaAsli.ContainsKey(rtBerita)) rtBerita.localScale = skalaAsli[rtBerita];

        // Fase 2: Gerakan halus berkelanjutan (Ken Burns zoom + breathing Barista)
        float waktuHidup = 0f;
        while (panelObj.activeSelf)
        {
            waktuHidup += Time.deltaTime;

            if (rtPanel != null && skalaAsli.ContainsKey(rtPanel))
            {
                float zoom = Mathf.Lerp(1f, 1.035f, Mathf.Clamp01(waktuHidup / 7f));
                rtPanel.localScale = skalaAsli[rtPanel] * zoom;
            }

            if (rtBarista != null && posisiAsli.ContainsKey(rtBarista) && skalaAsli.ContainsKey(rtBarista))
            {
                float napas = Mathf.Sin(waktuHidup * 2.2f);
                rtBarista.anchoredPosition = posisiAsli[rtBarista] + new Vector2(0f, napas * 3.5f);
                rtBarista.localScale = new Vector3(
                    skalaAsli[rtBarista].x,
                    skalaAsli[rtBarista].y * (1f + (napas + 1f) * 0.008f),
                    skalaAsli[rtBarista].z);
            }

            yield return null;
        }
    }

    IEnumerator PopDanDenyutTombol(RectTransform rt)
    {
        if (rt == null) yield break;
        yield return Pop(rt);

        while (rt != null && rt.gameObject.activeSelf)
        {
            float s = 1f + (Mathf.Sin(Time.time * 4f) + 1f) * 0.025f;
            rt.localScale = Vector3.one * s;
            yield return null;
        }
    }

    static Transform CariAnakRekursif(Transform induk, string nama)
    {
        if (induk == null) return null;
        foreach (Transform anak in induk)
        {
            if (anak.name == nama) return anak;
            var hasil = CariAnakRekursif(anak, nama);
            if (hasil != null) return hasil;
        }
        return null;
    }
}