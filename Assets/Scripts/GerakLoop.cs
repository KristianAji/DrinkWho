using UnityEngine;

/// <summary>
/// Menggeser objek UI terus-menerus (awan, burung) lalu mengulang dari sisi seberang.
/// Pasang di Image awan/burung. Batas memakai koordinat anchored position.
/// </summary>
public class GerakLoop : MonoBehaviour
{
    [Tooltip("Piksel per detik. Positif = ke kanan, negatif = ke kiri.")]
    public float kecepatan = 25f;
    public float batasKiri = -1100f;
    public float batasKanan = 1100f;
    [Tooltip("Jeda (detik) di luar layar sebelum muncul lagi. Isi 8-15 untuk burung agar tidak terus-terusan lewat.")]
    public float jedaSetelahLewat = 0f;

    [Header("Naik-turun (opsional, untuk burung)")]
    public float amplitudo = 0f;
    public float frekuensi = 5f;

    RectTransform rt;
    float x, yAwal, tunggu;

    void Awake()
    {
        rt = (RectTransform)transform;
        x = rt.anchoredPosition.x;
        yAwal = rt.anchoredPosition.y;
    }

    void Update()
    {
        if (tunggu > 0f)
        {
            tunggu -= Time.deltaTime;
            return;
        }

        x += kecepatan * Time.deltaTime;

        if (kecepatan > 0f && x > batasKanan) { x = batasKiri; tunggu = jedaSetelahLewat; }
        else if (kecepatan < 0f && x < batasKiri) { x = batasKanan; tunggu = jedaSetelahLewat; }

        rt.anchoredPosition = new Vector2(x, yAwal + Mathf.Sin(Time.time * frekuensi) * amplitudo);
    }
}
