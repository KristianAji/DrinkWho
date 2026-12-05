using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Komponen logika UI untuk scene Dapur (Dapur.unity).
/// Menghubungkan interaksi dapur dengan GameManager serta menggerakkan cairan blender, timer, dan klik slot.
/// Penataan dan pembuatan objek UI dilakukan langsung di scene Dapur (atau lewat SyncDapurUIEditor).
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

    [Header("Referensi UI Scene Dapur")]
    public GameObject kotakAvatarPelanggan;
    public Image avatarPelanggan;
    public RectTransform areaBlenderRt;
    public Image cairanBlender;
    public Image timerFill;
    public TMP_Text teksTimer;

    [Header("Indikator Gizi & Kadar Gula")]
    public Image bgStatusGizi;
    public TMP_Text teksStatusGizi;
    public Image barGulaFill;
    public Image barGiziFill;

    private float targetFillCairan;
    private Color targetWarnaCairan = new Color(0.85f, 0.94f, 0.98f, 0.85f);
    private int jumlahBahanSebelumnya = -1;
    private Coroutine korutinBounceBlender;
    private readonly Vector3[] skalaAwalSlot = new Vector3[8];
    private bool skalaSlotTercatat;

    void Start()
    {
        BindReferensiScene();
        SiapkanKlikSlot();

        if (GameManager.Instance != null)
            GameManager.Instance.HubungkanDapur(this);

        if (BahanManager.Instance != null)
            BahanManager.Instance.OnBahanBerubah += SegarkanSemuaTombolBahan;

        SegarkanSemuaTombolBahan();

        if (btnBuku != null)
        {
            btnBuku.onClick.RemoveAllListeners();
            btnBuku.onClick.AddListener(BukuResep.BukaBuku);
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

    void BindReferensiScene()
    {
        if (kotakAvatarPelanggan == null)
        {
            var tKotak = CariAnakRekursif(transform, "KotakAvatarPelanggan");
            if (tKotak != null) kotakAvatarPelanggan = tKotak.gameObject;
        }

        if (avatarPelanggan == null)
        {
            var tAvatar = CariAnakRekursif(transform, "AvatarPelanggan");
            if (tAvatar != null) avatarPelanggan = tAvatar.GetComponent<Image>();
        }

        if (avatarPelanggan != null && GameManager.Instance != null && GameManager.Instance.SpritePelangganAktif != null)
        {
            avatarPelanggan.sprite = GameManager.Instance.SpritePelangganAktif;
            avatarPelanggan.preserveAspect = true;
            if (kotakAvatarPelanggan != null) kotakAvatarPelanggan.SetActive(true);
            avatarPelanggan.gameObject.SetActive(true);
        }
        else if (kotakAvatarPelanggan != null)
        {
            kotakAvatarPelanggan.SetActive(false);
        }

        if (areaBlenderRt == null)
        {
            var tBlender = CariAnakRekursif(transform, "AreaBlender");
            if (tBlender != null) areaBlenderRt = tBlender.GetComponent<RectTransform>();
        }

        if (cairanBlender == null)
        {
            var tCairan = CariAnakRekursif(transform, "Cairan");
            if (tCairan != null) cairanBlender = tCairan.GetComponent<Image>();
        }
        if (cairanBlender != null)
        {
            cairanBlender.type = Image.Type.Filled;
            cairanBlender.fillMethod = Image.FillMethod.Vertical;
            cairanBlender.fillOrigin = (int)Image.OriginVertical.Bottom;
            cairanBlender.fillAmount = 0f;
        }

        if (timerFill == null || teksTimer == null)
        {
            var tBar = CariAnakRekursif(transform, "TimerDapurBar");
            if (tBar != null)
            {
                if (timerFill == null)
                {
                    var f = tBar.Find("Fill");
                    if (f != null) timerFill = f.GetComponent<Image>();
                }
                if (teksTimer == null)
                {
                    var t = tBar.Find("TeksTimer");
                    if (t != null) teksTimer = t.GetComponent<TMP_Text>();
                }
            }
        }

        if (btnBuku == null)
        {
            var tBuku = transform.Find("BtnBuku") ?? transform.Find("BtnBukuDapur");
            if (tBuku != null) btnBuku = tBuku.GetComponent<Button>();
        }
    }

    void Update()
    {
        if (cairanBlender != null)
        {
            cairanBlender.fillAmount = Mathf.Lerp(cairanBlender.fillAmount, targetFillCairan, Time.deltaTime * 8f);
            cairanBlender.color = Color.Lerp(cairanBlender.color, targetWarnaCairan, Time.deltaTime * 8f);
        }

        if (GameManager.Instance != null && timerFill != null)
        {
            float progres = GameManager.Instance.ProgresTimerPelanggan;
            timerFill.fillAmount = progres;

            if (progres > 0.5f)
                timerFill.color = new Color32(93, 187, 77, 255);
            else if (progres > 0.25f)
                timerFill.color = new Color32(242, 180, 56, 255);
            else
                timerFill.color = new Color32(224, 68, 56, 255);

            if (teksTimer != null)
            {
                int detik = Mathf.CeilToInt(Mathf.Max(0f, GameManager.Instance.SisaWaktuPelanggan));
                teksTimer.text = $"{detik}d";
            }
        }
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.LepasDapur(this);

        if (BahanManager.Instance != null)
            BahanManager.Instance.OnBahanBerubah -= SegarkanSemuaTombolBahan;
    }

    public void SegarkanSemuaTombolBahan()
    {
        var daftarTombol = GetComponentsInChildren<TombolBahan>(true);
        foreach (var tb in daftarTombol)
        {
            if (tb != null) tb.PerbaruiStatus();
        }
    }

    public void PerbaruiVisualRacikan(IReadOnlyList<BahanData> dipilih)
    {
        int jumlah = dipilih != null ? dipilih.Count : 0;

        if (btnSajikan != null)
        {
            btnSajikan.interactable = jumlah > 0;
            var img = btnSajikan.GetComponent<Image>();
            if (img != null)
                img.color = jumlah > 0 ? Color.white : new Color(0.72f, 0.72f, 0.72f, 0.65f);
        }

        int maksSlot = (ikonSlot != null && ikonSlot.Length > 0) ? ikonSlot.Length : 5;
        targetFillCairan = jumlah > 0 ? Mathf.Clamp01(jumlah / (float)maksSlot) : 0f;

        if (jumlah > 0 && dipilih != null)
        {
            Color campuran = Color.black;
            int hitung = 0;
            foreach (var b in dipilih)
            {
                if (b == null) continue;
                campuran += WarnaDariBahan(b.id);
                hitung++;
            }
            if (hitung > 0)
            {
                campuran /= hitung;
                campuran.a = 0.92f;
                targetWarnaCairan = campuran;
            }
        }
        else
        {
            targetWarnaCairan = new Color(0.85f, 0.94f, 0.98f, 0.4f);
        }

        if (jumlah > jumlahBahanSebelumnya && jumlah > 0 && areaBlenderRt != null)
        {
            if (korutinBounceBlender != null) StopCoroutine(korutinBounceBlender);
            korutinBounceBlender = StartCoroutine(BounceTransform(areaBlenderRt, Vector3.one, 1.07f, 0.18f));
        }

        if (ikonSlot != null && jumlah > jumlahBahanSebelumnya && jumlah > 0 && jumlah - 1 < ikonSlot.Length)
        {
            var imgSlot = ikonSlot[jumlah - 1];
            if (imgSlot != null)
            {
                Vector3 baseScale = (skalaSlotTercatat && (jumlah - 1) < skalaAwalSlot.Length)
                    ? skalaAwalSlot[jumlah - 1]
                    : Vector3.one;
                StartCoroutine(BounceTransform(imgSlot.rectTransform, baseScale, 1.2f, 0.2f));
            }
        }

        jumlahBahanSebelumnya = jumlah;
        PerbaruiIndikatorGizi(dipilih);
        SegarkanSemuaTombolBahan();
    }

    void PerbaruiIndikatorGizi(IReadOnlyList<BahanData> dipilih)
    {
        if (bgStatusGizi == null && teksStatusGizi == null && barGulaFill == null && barGiziFill == null)
            return;

        if (dipilih == null || dipilih.Count == 0)
        {
            if (bgStatusGizi != null) bgStatusGizi.color = new Color(0.47f, 0.43f, 0.39f, 1f);
            if (teksStatusGizi != null) teksStatusGizi.text = "PILIH BAHAN RACIKAN";
            if (barGulaFill != null)
            {
                barGulaFill.fillAmount = 0f;
                barGulaFill.color = new Color(0.24f, 0.68f, 0.42f, 1f);
            }
            if (barGiziFill != null) barGiziFill.fillAmount = 0f;
            return;
        }

        int totalGula = 0;
        int totalGizi = 0;
        foreach (var b in dipilih)
        {
            if (b == null) continue;
            SkorBahan(b.id, out int g, out int n);
            totalGula += g;
            totalGizi += n;
        }

        float pctGula = Mathf.Clamp01(totalGula / 100f);
        float pctGizi = Mathf.Clamp01(totalGizi / 100f);

        if (barGulaFill != null)
        {
            barGulaFill.fillAmount = pctGula;
            if (pctGula < 0.35f)
                barGulaFill.color = new Color(0.24f, 0.68f, 0.42f, 1f);
            else if (pctGula < 0.65f)
                barGulaFill.color = new Color(0.92f, 0.65f, 0.20f, 1f);
            else
                barGulaFill.color = new Color(0.86f, 0.27f, 0.22f, 1f);
        }

        if (barGiziFill != null)
        {
            barGiziFill.fillAmount = pctGizi;
            barGiziFill.color = new Color(0.18f, 0.62f, 0.44f, 1f);
        }

        string status;
        Color warnaBadge;
        if (totalGula >= 60)
        {
            status = "TINGGI GULA!";
            warnaBadge = new Color(0.78f, 0.25f, 0.21f, 1f);
        }
        else if (totalGizi >= 55)
        {
            status = "SEHAT & BERGIZI";
            warnaBadge = new Color(0.18f, 0.54f, 0.36f, 1f);
        }
        else if (totalGula <= 25)
        {
            status = "ALAMI • RENDAH GULA";
            warnaBadge = new Color(0.22f, 0.58f, 0.38f, 1f);
        }
        else
        {
            status = "MANIS SEIMBANG";
            warnaBadge = new Color(0.86f, 0.56f, 0.16f, 1f);
        }

        if (bgStatusGizi != null) bgStatusGizi.color = warnaBadge;
        if (teksStatusGizi != null) teksStatusGizi.text = status;
    }

    static void SkorBahan(string id, out int gula, out int gizi)
    {
        string key = string.IsNullOrEmpty(id) ? "" : id.Trim().ToLowerInvariant().Replace("_", " ");
        switch (key)
        {
            case "gula":               gula = 42; gizi = 0;  return;
            case "sirup caramel":      gula = 45; gizi = 0;  return;
            case "boba":               gula = 35; gizi = 4;  return;
            case "whipping cream":     gula = 28; gizi = 5;  return;
            case "cheese foam":        gula = 22; gizi = 10; return;
            case "air soda":           gula = 28; gizi = 0;  return;
            case "coklat":             gula = 24; gizi = 14; return;
            case "gula aren":          gula = 26; gizi = 10; return;
            case "madu":               gula = 16; gizi = 22; return;
            case "mangga":             gula = 18; gizi = 24; return;
            case "pisang":             gula = 14; gizi = 24; return;
            case "strawberry":         gula = 12; gizi = 26; return;
            case "jus jeruk":          gula = 14; gizi = 26; return;
            case "alpukat":            gula = 4;  gizi = 32; return;
            case "chia seed":          gula = 0;  gizi = 34; return;
            case "jahe":               gula = 0;  gizi = 32; return;
            case "kayu manis":         gula = 2;  gizi = 24; return;
            case "daun mint":          gula = 0;  gizi = 20; return;
            case "air kelapa":         gula = 6;  gizi = 28; return;
            case "air lemon":
            case "irisan lemon":       gula = 2;  gizi = 24; return;
            case "oat milk":           gula = 6;  gizi = 24; return;
            case "fresh milk":         gula = 8;  gizi = 22; return;
            case "yogurt":             gula = 10; gizi = 28; return;
            case "matcha":             gula = 2;  gizi = 26; return;
            case "cincau":             gula = 4;  gizi = 20; return;
            case "teh":                gula = 0;  gizi = 16; return;
            case "kopi":               gula = 0;  gizi = 12; return;
            case "air":
            case "es batu":            gula = 0;  gizi = 6;  return;
            default:                   gula = 8;  gizi = 12; return;
        }
    }

    void SiapkanKlikSlot()
    {
        if (ikonSlot == null) return;

        for (int i = 0; i < ikonSlot.Length; i++)
        {
            var imgSlot = ikonSlot[i];
            if (imgSlot == null) continue;

            if (i < skalaAwalSlot.Length)
                skalaAwalSlot[i] = imgSlot.rectTransform.localScale;

            int indeksSlot = i;
            Transform targetKlik = (imgSlot.transform.parent != null && imgSlot.transform.parent.name.StartsWith("Slot"))
                ? imgSlot.transform.parent
                : imgSlot.transform;

            var btn = targetKlik.GetComponent<Button>() ?? targetKlik.gameObject.AddComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.HapusBahanDiSlot(indeksSlot);
            });
        }
        skalaSlotTercatat = true;
    }

    IEnumerator BounceTransform(RectTransform rt, Vector3 skalaDasar, float puncak, float durasi)
    {
        if (rt == null) yield break;
        float t = 0f;
        while (t < durasi)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / durasi);
            float s = 1f + Mathf.Sin(k * Mathf.PI) * (puncak - 1f);
            rt.localScale = skalaDasar * s;
            yield return null;
        }
        rt.localScale = skalaDasar;
    }

    static Color WarnaDariBahan(string id)
    {
        switch (id)
        {
            case "teh": return new Color32(198, 108, 44, 255);
            case "kopi": return new Color32(92, 54, 30, 255);
            case "coklat": return new Color32(124, 68, 40, 255);
            case "matcha": return new Color32(122, 184, 84, 255);
            case "fresh_milk":
            case "oat_milk":
            case "yogurt":
            case "whipping_cream":
            case "cheese_foam": return new Color32(248, 242, 224, 255);
            case "mangga":
            case "madu":
            case "jus_jeruk": return new Color32(248, 184, 48, 255);
            case "air_lemon":
            case "irisan_lemon":
            case "pisang": return new Color32(248, 224, 88, 255);
            case "strawberry": return new Color32(232, 82, 98, 255);
            case "alpukat":
            case "daun_mint": return new Color32(138, 194, 82, 255);
            case "gula_aren":
            case "sirup_caramel":
            case "kayu_manis":
            case "jahe": return new Color32(188, 118, 52, 255);
            case "boba":
            case "cincau":
            case "chia_seed": return new Color32(72, 56, 48, 255);
            default: return new Color32(198, 234, 248, 255);
        }
    }

    static Transform CariAnakRekursif(Transform induk, string nama)
    {
        if (induk == null) return null;
        foreach (Transform anak in induk)
        {
            if (anak.name == nama) return anak;
            var hasil = CariAnakRekursif(anak, nama);
            if (hasil != null) return hasil;
        }
        return null;
    }
}
