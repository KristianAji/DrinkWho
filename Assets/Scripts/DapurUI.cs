using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Komponen UI untuk scene Dapur (Dapur.unity).
/// Berfungsi sebagai jembatan antara tampilan dapur dan GameManager.
/// </summary>
public class DapurUI : MonoBehaviour
{
    [Header("UI Teks")]
    public TMP_Text teksHintDapur;
    public TMP_Text teksDaftarBahan;

    [Header("UI Papan Catatan (Slot Bahan)")]
    public Image[] ikonSlot;

    [Header("Tombol")]
    public Button btnSajikan;
    public Button btnReset;
    public Button btnBuku;

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.HubungkanDapur(this);
        }

        if (BahanManager.Instance != null)
            BahanManager.Instance.OnBahanBerubah += SegarkanSemuaTombolBahan;

        SegarkanSemuaTombolBahan();

        if (btnBuku == null)
        {
            var tBuku = transform.Find("BtnBuku") ?? transform.Find("BtnBukuDapur");
            if (tBuku != null) btnBuku = tBuku.GetComponent<Button>();
        }

        if (btnBuku != null)
        {
            btnBuku.onClick.RemoveAllListeners();
            btnBuku.onClick.AddListener(() =>
            {
                BukuResep.BukaBuku();
            });
        }

        if (btnSajikan != null)
        {
            btnSajikan.onClick.RemoveAllListeners();
            btnSajikan.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null) GameManager.Instance.Sajikan();
            });
        }

        if (btnReset != null)
        {
            btnReset.onClick.RemoveAllListeners();
            btnReset.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null) GameManager.Instance.ResetBahan();
            });
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LepasDapur(this);
        }

        if (BahanManager.Instance != null)
        {
            BahanManager.Instance.OnBahanBerubah -= SegarkanSemuaTombolBahan;
        }
    }

    public void SegarkanSemuaTombolBahan()
    {
        var daftarTombol = GetComponentsInChildren<TombolBahan>(true);
        foreach (var tb in daftarTombol)
        {
            if (tb != null) tb.PerbaruiStatus();
        }
    }
}