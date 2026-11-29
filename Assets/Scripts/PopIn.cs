using UnityEngine;

/// <summary>
/// Efek "muncul membesar" setiap kali objek diaktifkan.
/// Membesar dari titik PIVOT, jadi kalau pivot kartu ada di ujung ekor gelembung,
/// kartu terlihat keluar dari mulut pelanggan.
/// Pasang di PanelHasil.
/// </summary>
public class PopIn : MonoBehaviour
{
    public float durasi = 0.25f;
    [Range(0f, 1f)] public float skalaAwal = 0.3f;

    Vector3 skalaAsli = Vector3.one;
    bool sudahInit;
    float waktu;

    void Awake()
    {
        skalaAsli = transform.localScale;
        sudahInit = true;
    }

    void OnEnable()
    {
        if (!sudahInit)
        {
            skalaAsli = transform.localScale;
            sudahInit = true;
        }

        waktu = 0f;
        transform.localScale = skalaAsli * skalaAwal;
    }

    void Update()
    {
        if (waktu >= durasi) return;

        waktu += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(waktu / durasi);

        // ease-out-back: membesar sedikit melewati ukuran asli lalu mengendap
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float e = 1f + c3 * Mathf.Pow(k - 1f, 3f) + c1 * Mathf.Pow(k - 1f, 2f);

        transform.localScale = skalaAsli * Mathf.LerpUnclamped(skalaAwal, 1f, e);

        if (k >= 1f) transform.localScale = skalaAsli;
    }
}