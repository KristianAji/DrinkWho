using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

    int indeks = -1;
    bool sibuk, mengetik, lewatiKetik, selesai;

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

        StartCoroutine(PindahPanel(0));
    }

    // Dipanggil TapArea
    public void Lanjut()
    {
        if (sibuk || selesai) return;

        // Tap saat teks masih diketik: tampilkan semuanya dulu
        if (mengetik) { lewatiKetik = true; return; }

        var p = panel[indeks];
        if (p.lanjutLewatTombol || p.otomatisLanjut) return;

        if (indeks + 1 >= panel.Length) Selesai();
        else StartCoroutine(PindahPanel(indeks + 1));
    }

    // Tombol "Ya, ayo mulai!" -> panel berikutnya (Panel 5)
    void MajuDariTombol()
    {
        if (sibuk || selesai) return;
        if (indeks + 1 >= panel.Length) Selesai();
        else StartCoroutine(PindahPanel(indeks + 1));
    }

    // Tombol "Lewati", akhir panel terakhir, atau otomatis
    public void Selesai()
    {
        if (selesai) return;
        selesai = true;
        StatusIntro.Tandai();
        StopAllCoroutines();
        StartCoroutine(KeluarKeGame());
    }

    IEnumerator PindahPanel(int baru)
    {
        sibuk = true;
        tombolMulai.gameObject.SetActive(false);

        if (indeks >= 0)
        {
            yield return Fade(1f);
            panel[indeks].panel.SetActive(false);
        }

        indeks = baru;
        var p = panel[indeks];
        p.panel.SetActive(true);
        if (p.teks != null) p.teks.text = "";

        yield return Fade(0f);
        sibuk = false;

        if (p.popSaatMasuk != null) StartCoroutine(Pop(p.popSaatMasuk));

        yield return Ketik(p);

        if (p.lanjutLewatTombol)
        {
            tombolMulai.gameObject.SetActive(true);
        }
        else if (p.otomatisLanjut)
        {
            yield return new WaitForSeconds(p.jedaOtomatis);
            Selesai();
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
        float awal = fade.alpha;
        float t = 0f;
        while (t < durasiFade)
        {
            t += Time.deltaTime;
            fade.alpha = Mathf.Lerp(awal, target, t / durasiFade);
            yield return null;
        }
        fade.alpha = target;
    }
}