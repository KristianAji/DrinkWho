using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Mengelola interaksi pada Menu Utama (MainMenu).
/// Mendukung tombol Mulai Baru, Lanjutkan (quick resume), dan panel Pilih Data (Load Game / Multi-Slot).
/// Permainan BARU melewati scene Intro lebih dulu; Lanjutkan langsung ke game.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Nama Scene")]
    [SerializeField] private string gameSceneName = "Game";
    [SerializeField] private string introSceneName = "Intro";

    string TargetScene
    {
        get
        {
            if (Application.CanStreamedLevelBeLoaded("Kasir")) return "Kasir";
            return gameSceneName;
        }
    }

    [Header("Referensi UI Tombol")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button loadGameButton;

    [Header("Panel Load Game / Multi-Slot")]
    [SerializeField] private PanelLoadGame panelLoadGame;

    private void Start()
    {
        if (loadGameButton != null)
        {
            loadGameButton.onClick.RemoveAllListeners();
            loadGameButton.onClick.AddListener(BukaLoadGame);
        }

        SegarkanTombol();
    }

    /// <summary>
    /// Memperbarui status dan label tombol Resume sesuai save data yang tersedia.
    /// </summary>
    public void SegarkanTombol()
    {
        int slot = SaveSystem.Ada(SaveSystem.SlotAktif)
            ? SaveSystem.SlotAktif
            : SaveSystem.SlotTersediaPertama();

        bool adaSave = SaveSystem.Ada(slot);

        if (resumeButton != null)
        {
            resumeButton.interactable = adaSave;

            var teks = resumeButton.GetComponentInChildren<TMPro.TMP_Text>();
            if (teks != null)
            {
                teks.alpha = adaSave ? 1f : 0.4f;

                if (adaSave)
                {
                    DataSimpan data;
                    if (SaveSystem.Muat(out data, slot))
                    {
                        teks.text = $"Lanjutkan  •  Hari {data.hariKe} • Lv.{data.level} (S{slot})";
                    }
                    else
                    {
                        teks.text = "Lanjutkan";
                    }
                }
                else
                {
                    teks.text = "Lanjutkan";
                }
            }
        }
    }

    /// <summary>
    /// Membuka panel pop-up 3 slot penyimpanan.
    /// </summary>
    public void BukaLoadGame()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();

        if (panelLoadGame != null)
        {
            panelLoadGame.Buka();
        }
        else
        {
            Debug.LogWarning("[MainMenu] PanelLoadGame belum dihubungkan pada Inspector!");
        }
    }

    /// <summary>
    /// Dipanggil saat tombol Mulai Baru ditekan.
    /// Jika ada PanelLoadGame, buka panel agar pemain dapat memilih slot yang diinginkan.
    /// </summary>
    public void NewGame()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();

        if (panelLoadGame != null)
        {
            panelLoadGame.Buka();
            return;
        }

        // Fallback jika panel belum dipasang di scene: game baru lewat intro
        SaveSystem.Hapus(SaveSystem.SlotAktif);
        AlurIntro.Mulai(TargetScene, introSceneName);
    }

    /// <summary>
    /// Melanjutkan permainan dari slot terakhir atau slot yang ada (tanpa intro).
    /// </summary>
    public void Resume()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();

        int slot = SaveSystem.Ada(SaveSystem.SlotAktif)
            ? SaveSystem.SlotAktif
            : SaveSystem.SlotTersediaPertama();

        if (!SaveSystem.Ada(slot)) return;

        SaveSystem.SlotAktif = slot;
        SaveSystem.LanjutDariSave = true;
        SceneManager.LoadScene(TargetScene);
    }

    public void Quit()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}