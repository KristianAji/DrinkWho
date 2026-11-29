using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pasang di tiap tombol bahan (Btn_teh, Btn_air, dst) di dalam RakBahan.
/// Otomatis mengunci tombol jika bahan belum dibeli di Tech Tree.
/// </summary>
[RequireComponent(typeof(Button))]
public class TombolBahan : MonoBehaviour
{
    public BahanData bahan;
    public GameManager gm;

    private Button btn;
    private Image img;
    private bool sudahSubscribe;

    void Awake()
    {
        btn = GetComponent<Button>();
        img = GetComponent<Image>();
    }

    void Start()
    {
        if (gm == null) gm = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();

        if (bahan == null)
        {
            Debug.LogWarning("TombolBahan pada " + name + ": kolom Bahan belum diisi.");
            return;
        }

        // Gambar tombol mengikuti ikon bahan
        if (img != null && bahan.ikon != null)
        {
            img.sprite = bahan.ikon;
            img.preserveAspect = true;
        }

        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() =>
        {
            if (BahanManager.Instance != null && !BahanManager.Instance.SudahDibeli(bahan))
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

    /// <summary>
    /// Menyinkronkan tampilan dan interaksi tombol dengan status kepemilikan bahan.
    /// </summary>
    public void PerbaruiStatus()
    {
        if (btn == null) btn = GetComponent<Button>();
        if (img == null) img = GetComponent<Image>();

        bool terbuka = bahan != null &&
                       (BahanManager.Instance == null || BahanManager.Instance.SudahDibeli(bahan));

        if (btn != null)
            btn.interactable = terbuka;

        if (img != null)
            img.color = terbuka ? Color.white : new Color(0.25f, 0.25f, 0.25f, 0.45f);
    }
}