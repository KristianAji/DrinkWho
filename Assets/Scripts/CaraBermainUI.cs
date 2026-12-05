using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mengelola tombol dan panel modal "Cara Bermain" di MainMenu.
/// Seluruh elemen visual sudah terpasang langsung di MainMenu.unity.
/// </summary>
public class CaraBermainUI : MonoBehaviour
{
    [Header("Referensi UI")]
    public Button btnBukaCaraBermain;
    public GameObject panelCaraBermain;
    public Button btnTutupAtas;
    public Button btnMengerti;

    void Start()
    {
        if (panelCaraBermain != null)
            panelCaraBermain.SetActive(false);

        if (btnBukaCaraBermain != null)
        {
            btnBukaCaraBermain.onClick.RemoveAllListeners();
            btnBukaCaraBermain.onClick.AddListener(BukaPanel);
        }

        if (btnTutupAtas != null)
        {
            btnTutupAtas.onClick.RemoveAllListeners();
            btnTutupAtas.onClick.AddListener(TutupPanel);
        }

        if (btnMengerti != null)
        {
            btnMengerti.onClick.RemoveAllListeners();
            btnMengerti.onClick.AddListener(TutupPanel);
        }
    }

    public void BukaPanel()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        if (panelCaraBermain != null) panelCaraBermain.SetActive(true);
    }

    public void TutupPanel()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        if (panelCaraBermain != null) panelCaraBermain.SetActive(false);
    }
}
