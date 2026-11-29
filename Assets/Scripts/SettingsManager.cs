using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Mengelola panel Settings: volume musik, SFX, dan fullscreen.
/// Simpan preferensi ke PlayerPrefs supaya tetap saat game dibuka ulang.
/// 
/// Cara pakai:
/// 1. Buat Panel "PanelSettings" di Canvas MainMenu (awalnya nonaktif).
/// 2. Pasang script ini di GameObject mana saja (misalnya "SettingsManager").
/// 3. Hubungkan field di Inspector (panelSettings, sliderMusik, sliderSFX, toggleFullscreen).
/// 4. Buat AudioMixer dengan dua exposed parameter bernama "VolMusik" dan "VolSFX".
/// 5. Tombol "Settings" di menu → panggil TampilkanSettings().
///    Tombol "Tutup" di panel → panggil TutupSettings().
/// </summary>
public class SettingsManager : MonoBehaviour
{
    [Header("Panel")]
    [Tooltip("Panel UI Settings yang akan ditampilkan/disembunyikan.")]
    [SerializeField] private GameObject panelSettings;

    [Header("Audio Mixer (opsional)")]
    [Tooltip("AudioMixer dengan parameter exposed 'VolMusik' dan 'VolSFX'. Kosongkan jika belum pakai Mixer.")]
    [SerializeField] private AudioMixer audioMixer;

    [Header("Slider Volume")]
    [SerializeField] private Slider sliderMusik;
    [SerializeField] private Slider sliderSFX;

    [Header("Label Nilai (opsional)")]
    [Tooltip("TMP_Text untuk menampilkan angka persen musik, misal '80%'. Boleh kosong.")]
    [SerializeField] private TMP_Text labelNilaiMusik;
    [Tooltip("TMP_Text untuk menampilkan angka persen SFX, misal '80%'. Boleh kosong.")]
    [SerializeField] private TMP_Text labelNilaiSFX;

    [Header("Toggle Fullscreen")]
    [SerializeField] private Toggle toggleFullscreen;

    // ----- Kunci PlayerPrefs -----
    const string KUNCI_MUSIK   = "vol_musik";
    const string KUNCI_SFX     = "vol_sfx";
    const string KUNCI_FULL    = "fullscreen";

    // ----- Default -----
    const float DEFAULT_MUSIK  = 0.8f;
    const float DEFAULT_SFX    = 0.8f;

    void Awake()
    {
        // Pastikan panel tertutup di awal
        if (panelSettings != null)
            panelSettings.SetActive(false);
    }

    void Start()
    {
        MuatPengaturan();
        DaftarkanListener();
    }

    // =========================================================
    //  Tampilkan / Tutup
    // =========================================================

    public void TampilkanSettings()
    {
        if (panelSettings != null)
            panelSettings.SetActive(true);
    }

    public void TutupSettings()
    {
        if (panelSettings != null)
            panelSettings.SetActive(false);
    }

    // =========================================================
    //  Muat pengaturan tersimpan ke UI
    // =========================================================

    void MuatPengaturan()
    {
        float musik   = PlayerPrefs.GetFloat(KUNCI_MUSIK, DEFAULT_MUSIK);
        float sfx     = PlayerPrefs.GetFloat(KUNCI_SFX,   DEFAULT_SFX);
        bool  fullscr = PlayerPrefs.GetInt(KUNCI_FULL, Screen.fullScreen ? 1 : 0) == 1;

        // Terapkan ke slider (listener belum aktif, jadi atur value langsung)
        if (sliderMusik != null) sliderMusik.value = musik;
        if (sliderSFX   != null) sliderSFX.value   = sfx;
        if (toggleFullscreen != null) toggleFullscreen.isOn = fullscr;

        // Terapkan ke audio & layar
        TerapkanVolMusik(musik);
        TerapkanVolSFX(sfx);
        TerapkanFullscreen(fullscr);

        // Update label
        UpdateLabelMusik(musik);
        UpdateLabelSFX(sfx);
    }

    // =========================================================
    //  Daftarkan listener slider & toggle
    // =========================================================

    void DaftarkanListener()
    {
        if (sliderMusik != null)
            sliderMusik.onValueChanged.AddListener(OnMusikBerubah);

        if (sliderSFX != null)
            sliderSFX.onValueChanged.AddListener(OnSFXBerubah);

        if (toggleFullscreen != null)
            toggleFullscreen.onValueChanged.AddListener(OnFullscreenBerubah);
    }

    // =========================================================
    //  Callback perubahan nilai
    // =========================================================

    void OnMusikBerubah(float nilai)
    {
        TerapkanVolMusik(nilai);
        UpdateLabelMusik(nilai);
        PlayerPrefs.SetFloat(KUNCI_MUSIK, nilai);
        PlayerPrefs.Save();
    }

    void OnSFXBerubah(float nilai)
    {
        TerapkanVolSFX(nilai);
        UpdateLabelSFX(nilai);
        PlayerPrefs.SetFloat(KUNCI_SFX, nilai);
        PlayerPrefs.Save();
    }

    void OnFullscreenBerubah(bool aktif)
    {
        TerapkanFullscreen(aktif);
        PlayerPrefs.SetInt(KUNCI_FULL, aktif ? 1 : 0);
        PlayerPrefs.Save();
    }

    // =========================================================
    //  Terapkan ke sistem
    // =========================================================

    void TerapkanVolMusik(float nilai)
    {
        if (audioMixer != null)
        {
            // Konversi linear (0-1) ke decibel; -80 dB = bisu
            float dB = nilai > 0.001f ? Mathf.Log10(nilai) * 20f : -80f;
            audioMixer.SetFloat("VolMusik", dB);
        }
        else if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetVolumeMusik(nilai);
        }
        else
        {
            // Fallback: pakai AudioListener global (hanya ada 1 slider efektif)
            AudioListener.volume = nilai;
        }
    }

    void TerapkanVolSFX(float nilai)
    {
        if (audioMixer != null)
        {
            float dB = nilai > 0.001f ? Mathf.Log10(nilai) * 20f : -80f;
            audioMixer.SetFloat("VolSFX", dB);
        }
        else if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetVolumeSFX(nilai);
        }
    }

    void TerapkanFullscreen(bool aktif)
    {
        Screen.fullScreen = aktif;
    }

    // =========================================================
    //  Update label persen
    // =========================================================

    void UpdateLabelMusik(float nilai)
    {
        if (labelNilaiMusik != null)
            labelNilaiMusik.text = Mathf.RoundToInt(nilai * 100f) + "%";
    }

    void UpdateLabelSFX(float nilai)
    {
        if (labelNilaiSFX != null)
            labelNilaiSFX.text = Mathf.RoundToInt(nilai * 100f) + "%";
    }

    // =========================================================
    //  Reset ke default (opsional, hubungkan ke tombol "Reset")
    // =========================================================

    public void ResetKeDefault()
    {
        if (sliderMusik != null) sliderMusik.value = DEFAULT_MUSIK;
        if (sliderSFX   != null) sliderSFX.value   = DEFAULT_SFX;
        if (toggleFullscreen != null) toggleFullscreen.isOn = true;
    }
}
