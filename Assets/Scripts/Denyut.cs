using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Membuat objek UI berdenyut (skala dan transparansi). Dipakai untuk kilau mata barista
/// di Panel 4 dan kilau pada kunci di Panel 1. Pasang di Image kilau.
/// </summary>
public class Denyut : MonoBehaviour
{
    public float skalaMin = 0.8f;
    public float skalaMaks = 1.2f;
    public float kecepatan = 3f;
    [Tooltip("Geser fase agar dua kilau tidak berdenyut serempak.")]
    public float offsetFase = 0f;
    public bool denyutTransparansi = true;

    Graphic grafik;
    Vector3 skalaAwal;

    void Awake()
    {
        skalaAwal = transform.localScale;
        grafik = GetComponent<Graphic>();
    }

    void Update()
    {
        float k = (Mathf.Sin(Time.time * kecepatan + offsetFase) + 1f) * 0.5f;
        transform.localScale = skalaAwal * Mathf.Lerp(skalaMin, skalaMaks, k);

        if (denyutTransparansi && grafik != null)
        {
            var c = grafik.color;
            c.a = Mathf.Lerp(0.5f, 1f, k);
            grafik.color = c;
        }
    }
}
