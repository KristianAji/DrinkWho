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