using UnityEngine;

/// <summary>
/// Mengelola pemutaran musik latar (BGM) dan efek suara (SFX) di seluruh game.
/// Berfungsi sebagai Singleton yang tidak dihancurkan saat berganti scene (DontDestroyOnLoad).
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Daftar Klip Audio")]
    public AudioClip bgmUtama;
    public AudioClip sfxKlikTombol;
    public AudioClip sfxSajikan;

    void Awake()
    {
        // Singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Jika AudioSource belum dihubungkan di Inspector, otomatis buat atau cari
        if (bgmSource == null)
        {
            var sources = GetComponents<AudioSource>();
            if (sources.Length > 0) bgmSource = sources[0];
            else bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;
        }

        if (sfxSource == null)
        {
            var sources = GetComponents<AudioSource>();
            if (sources.Length > 1) sfxSource = sources[1];
            else sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
        }

        MuatPengaturanVolume();
    }

    void Start()
    {
        if (bgmSource != null && bgmUtama != null && !bgmSource.isPlaying)
        {
            bgmSource.clip = bgmUtama;
            bgmSource.loop = true;
            bgmSource.Play();
        }
    }

    public void PutarSFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    public void PutarSuaraKlik()
    {
        if (sfxKlikTombol != null)
            PutarSFX(sfxKlikTombol);
    }

    public void SetVolumeMusik(float nilai)
    {
        if (bgmSource != null)
            bgmSource.volume = Mathf.Clamp01(nilai);
    }

    public void SetVolumeSFX(float nilai)
    {
        if (sfxSource != null)
            sfxSource.volume = Mathf.Clamp01(nilai);
    }

    public void MuatPengaturanVolume()
    {
        float volM = PlayerPrefs.GetFloat("vol_musik", 0.8f);
        float volS = PlayerPrefs.GetFloat("vol_sfx", 0.8f);
        SetVolumeMusik(volM);
        SetVolumeSFX(volS);
    }
}
