using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PauseManager : MonoBehaviour
{
    [Header("Panel Popup")]
    public GameObject panelPause;

    void Start()
    {
        if (panelPause != null)
            panelPause.SetActive(false);
    }

    void Update()
    {
        if (CekInputEscape())
        {
            if (panelPause != null && panelPause.activeSelf)
            {
                Lanjutkan();
                return;
            }

            // Tutup panel BukuResep / TechTree terlebih dahulu jika sedang terbuka
            if (BukuResep.Instance != null &&
                BukuResep.Instance.panelBuku != null &&
                BukuResep.Instance.panelBuku.activeSelf)
            {
                BukuResep.Instance.Tutup();
                return;
            }

            if (TechTreeUI.Instance != null &&
                TechTreeUI.Instance.panelTechTree != null &&
                TechTreeUI.Instance.panelTechTree.activeSelf)
            {
                TechTreeUI.Instance.Tutup();
                return;
            }

            if (TugasUI.Instance != null && TugasUI.Instance.SedangTerbuka)
            {
                TugasUI.Instance.TutupModal();
                return;
            }

            // Jangan buka Pause saat berada di layar Rekap / Game Over
            if (GameManager.Instance != null && GameManager.Instance.SedangDiRekap)
                return;

            BukaPause();
        }
    }

    private bool CekInputEscape()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
        if (Input.GetKeyDown(KeyCode.Escape))
            return true;
#endif
        return false;
    }

    public void BukaPause()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        Time.timeScale = 0f; // Menghentikan timer dan pergerakan game
        if (panelPause != null)
        {
            var c = panelPause.GetComponent<Canvas>();
            if (c == null) c = panelPause.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 100;
            if (panelPause.GetComponent<GraphicRaycaster>() == null)
                panelPause.AddComponent<GraphicRaycaster>();

            panelPause.transform.SetAsLastSibling();
            panelPause.SetActive(true);
        }
    }

    public void Lanjutkan()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        if (panelPause != null)
            panelPause.SetActive(false);

        // Jika BukuResep atau TechTree masih terbuka di belakang Pause, biarkan tetap pause (0f); jika tertutup, lanjutkan (1f)
        bool bukuMasihBuka = BukuResep.Instance != null &&
                             BukuResep.Instance.panelBuku != null &&
                             BukuResep.Instance.panelBuku.activeSelf;
        bool techTreeMasihBuka = TechTreeUI.Instance != null &&
                                 TechTreeUI.Instance.panelTechTree != null &&
                                 TechTreeUI.Instance.panelTechTree.activeSelf;
        bool tugasMasihBuka = TugasUI.Instance != null && TugasUI.Instance.SedangTerbuka;
        Time.timeScale = (bukuMasihBuka || techTreeMasihBuka || tugasMasihBuka) ? 0f : 1f;
    }

    public void KeMenuUtama()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        if (BukuResep.Instance != null) BukuResep.Instance.Tutup();
        if (TechTreeUI.Instance != null) TechTreeUI.Instance.Tutup();
        if (TugasUI.Instance != null && TugasUI.Instance.SedangTerbuka) TugasUI.Instance.TutupModal();
        Time.timeScale = 1f; // Pastikan waktu normal sebelum pindah scene
        SceneManager.LoadScene("MainMenu");
    }
}