using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pasang di tiap tombol bahan (Btn_teh, Btn_air, dst) di dalam RakBahan.
/// Mengunci tombol jika bahan belum dibeli atau stok habis, dan menyinkronkan label stok/nama/dipilih yang sudah ada di scene.
/// </summary>
[RequireComponent(typeof(Button))]
public class TombolBahan : MonoBehaviour
{
    public BahanData bahan;
    public GameManager gm;

    [Header("Referensi Label (diisi di Scene / SyncDapurUIEditor)")]
    [SerializeField] private TMP_Text teksStok;
    [SerializeField] private GameObject bgNamaObj;
    [SerializeField] private TMP_Text teksNama;
    [SerializeField] private TMP_Text teksDipilih;

    private Button btn;
    private Image img;
    private bool sudahSubscribe;

    void Awake()
    {
        btn = GetComponent<Button>();
        img = GetComponent<Image>();
        CariLabelJikaKosong();
    }

    void Start()
    {
        if (gm == null) gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();

        if (bahan == null)
        {
            Debug.LogWarning("TombolBahan pada " + name + ": kolom Bahan belum diisi.");
            return;
        }

        if (img != null && bahan.ikon != null)
        {
            img.sprite = bahan.ikon;
            img.preserveAspect = true;
        }

        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() =>
        {
            if (BahanManager.Instance != null && !BahanManager.Instance.AdaStok(bahan))
                return;

            if (gm == null) gm = GameManager.Instance;
            if (gm != null) gm.PilihBahan(bahan);
        });

        SubscribeBahanManager();
        PerbaruiStatus();
    }

    void OnEnable()
    {
        SubscribeBahanManager();
        PerbaruiStatus();
    }

    void OnDestroy()
    {
        if (sudahSubscribe && BahanManager.Instance != null)
        {
            BahanManager.Instance.OnBahanBerubah -= PerbaruiStatus;
            sudahSubscribe = false;
        }
    }

    void SubscribeBahanManager()
    {
        if (sudahSubscribe || BahanManager.Instance == null) return;
        BahanManager.Instance.OnBahanBerubah += PerbaruiStatus;
        sudahSubscribe = true;
    }

    void CariLabelJikaKosong()
    {
        if (teksStok == null)
        {
            var existing = transform.Find("LabelStok");
            if (existing != null) teksStok = existing.GetComponent<TMP_Text>();
        }

        if (bgNamaObj == null)
        {
            var existingBg = transform.Find("LabelNamaBg");
            if (existingBg != null) bgNamaObj = existingBg.gameObject;
        }

        if (teksNama == null)
        {
            var existingNama = bgNamaObj != null
                ? bgNamaObj.transform.Find("LabelNama")
                : transform.Find("LabelNama");
            if (existingNama != null) teksNama = existingNama.GetComponent<TMP_Text>();
        }

        if (teksDipilih == null)
        {
            var existingCek = transform.Find("LabelDipilih");
            if (existingCek != null) teksDipilih = existingCek.GetComponent<TMP_Text>();
        }
    }

    /// <summary>
    /// Menyinkronkan tampilan dan interaksi tombol dengan status kepemilikan, stok, dan pilihan aktif.
    /// </summary>
    public void PerbaruiStatus()
    {
        if (btn == null) btn = GetComponent<Button>();
        if (img == null) img = GetComponent<Image>();
        CariLabelJikaKosong();

        bool terbuka = bahan != null &&
                       (BahanManager.Instance == null || BahanManager.Instance.SudahDibeli(bahan));
        int stok = (bahan != null && BahanManager.Instance != null)
            ? BahanManager.Instance.AmbilStok(bahan)
            : 10;
        bool bisaDipakai = terbuka && (BahanManager.Instance == null || stok > 0);
        bool sedangDipilih = bisaDipakai && GameManager.Instance != null && GameManager.Instance.ApakahBahanDipilih(bahan);

        if (btn != null)
            btn.interactable = bisaDipakai;

        if (img != null)
        {
            if (bahan != null && bahan.ikon != null && img.sprite != bahan.ikon)
            {
                img.sprite = bahan.ikon;
                img.preserveAspect = true;
            }

            if (!terbuka)
                img.color = new Color(0.25f, 0.25f, 0.25f, 0.45f);
            else if (stok <= 0)
                img.color = new Color(0.65f, 0.45f, 0.45f, 0.65f);
            else if (sedangDipilih)
                img.color = new Color(1f, 0.96f, 0.72f, 1f);
            else
                img.color = Color.white;
        }

        if (teksStok != null)
        {
            teksStok.gameObject.SetActive(terbuka);
            if (terbuka)
            {
                if (stok <= 0)
                {
                    teksStok.text = "HABIS";
                    teksStok.color = new Color32(235, 65, 65, 255);
                }
                else if (stok <= 2)
                {
                    teksStok.text = stok.ToString();
                    teksStok.color = new Color32(255, 165, 45, 255);
                }
                else
                {
                    teksStok.text = stok.ToString();
                    teksStok.color = new Color32(255, 245, 220, 255);
                }
            }
        }

        if (bgNamaObj != null)
            bgNamaObj.SetActive(terbuka);

        if (teksNama != null)
        {
            teksNama.gameObject.SetActive(terbuka);
            if (terbuka && bahan != null)
                teksNama.text = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(bahan.id.Replace('_', ' '));
        }

        if (teksDipilih != null)
            teksDipilih.gameObject.SetActive(sedangDipilih);
    }
}
