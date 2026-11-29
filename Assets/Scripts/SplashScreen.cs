using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Menangani tampilan layar logo pembuka (Splash Screen / Intro)
/// dengan animasi Fade In, jeda tampil, lalu Fade Out sebelum pindah ke MainMenu.
/// Kompatibel penuh dengan New Input System package dan Legacy Input Manager.
/// </summary>
public class SplashScreen : MonoBehaviour
{
    [Header("Pengaturan Scene")]
    [Tooltip("Nama scene menu utama tujuan setelah splash selesai.")]
    public string namaSceneTujuan = "MainMenu";

    [Header("Pengaturan Waktu (Detik)")]
    [Tooltip("Durasi logo memudar masuk (fade in).")]
    public float durasiFadeIn = 1.0f;

    [Tooltip("Berapa lama logo tampil jelas di layar penuh.")]
    public float durasiTampil = 2.0f;

    [Tooltip("Durasi logo memudar keluar (fade out).")]
    public float durasiFadeOut = 0.8f;

    [Tooltip("Apakah pemain bisa menekan sembarang tombol/klik mouse untuk melewati splash?")]
    public bool izinkanSkip = true;

    [Header("Referensi UI")]
    [Tooltip("CanvasGroup pada objek LogoGame (atau Container) untuk mengatur transparansi.")]
    public CanvasGroup canvasGroupLogo;

    private bool sedangPindah = false;

    void Start()
    {
        // Pastikan mulai dari transparan (alpha 0)
        if (canvasGroupLogo != null)
        {
            canvasGroupLogo.alpha = 0f;
        }

        StartCoroutine(AlurSplash());
    }

    void Update()
    {
        // Pemain bisa klik mouse atau tekan sembarang tombol untuk lewati (skip)
        if (izinkanSkip && !sedangPindah && CekInputSkip())
        {
            StopAllCoroutines();
            StartCoroutine(PindahKeMenu());
        }
    }

    /// <summary>
    /// Mendeteksi input pemain secara aman, kompatibel dengan New Input System dan Old Input Manager.
    /// </summary>
    private bool CekInputSkip()
    {
#if ENABLE_INPUT_SYSTEM
        // New Input System
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            return true;

        if (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame))
            return true;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            return true;

        return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
        // Legacy Input Manager (jika project disetel ke Old)
        return Input.anyKeyDown || Input.GetMouseButtonDown(0);
#else
        return false;
#endif
    }

    IEnumerator AlurSplash()
    {
        // 1. Fade In (Muncul perlahan)
        float t = 0f;
        while (t < durasiFadeIn)
        {
            t += Time.deltaTime;
            if (canvasGroupLogo != null)
                canvasGroupLogo.alpha = Mathf.Clamp01(t / durasiFadeIn);
            yield return null;
        }
        if (canvasGroupLogo != null) canvasGroupLogo.alpha = 1f;

        // 2. Diam sejenak menampilkan logo
        yield return new WaitForSeconds(durasiTampil);

        // 3. Fade Out lalu pindah scene
        yield return StartCoroutine(PindahKeMenu());
    }

    IEnumerator PindahKeMenu()
    {
        sedangPindah = true;

        float t = 0f;
        float startAlpha = canvasGroupLogo != null ? canvasGroupLogo.alpha : 1f;

        while (t < durasiFadeOut)
        {
            t += Time.deltaTime;
            if (canvasGroupLogo != null)
                canvasGroupLogo.alpha = Mathf.Lerp(startAlpha, 0f, t / durasiFadeOut);
            yield return null;
        }

        if (canvasGroupLogo != null) canvasGroupLogo.alpha = 0f;

        SceneManager.LoadScene(namaSceneTujuan);
    }
}
