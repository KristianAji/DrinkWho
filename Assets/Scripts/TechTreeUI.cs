using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class SlotTierTechTree
{
    public int nomorTier;
    public int levelMinimum;
    public Image bgHeader;
    public TMP_Text teksJudul;
}

[System.Serializable]
public class SlotKartuTechTree
{
    public BahanData bahan;
    public Image latarKartu;
    public Image ikon;
    public TMP_Text teksNama;
    public TMP_Text teksStatus;
    public Button tombol;
}

/// <summary>
/// Mengatur UI Tech Tree (Penelitian Bahan) berbasis Grid per-Tier di HUD Kasir.
/// Seluruh tampilan panel sudah di-bake di scene Kasir; script ini hanya memperbarui data & interaksi.
/// </summary>
public class TechTreeUI : MonoBehaviour
{
    public static TechTreeUI Instance { get; private set; }

    [Header("Referensi Panel & Tombol")]
    public GameObject panelTechTree;
    public Button btnBukaTechTree;
    public Button btnTutupTechTree;
    public TMP_Text teksInfoHeader;

    [Header("Daftar Slot yang Sudah Di-bake di Scene")]
    public List<SlotTierTechTree> daftarTier = new List<SlotTierTechTree>();
    public List<SlotKartuTechTree> daftarKartu = new List<SlotKartuTechTree>();

    private bool sudahSubscribe;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        if (btnBukaTechTree != null)
        {
            btnBukaTechTree.onClick.RemoveAllListeners();
            btnBukaTechTree.onClick.AddListener(Buka);
        }

        if (btnTutupTechTree != null)
        {
            btnTutupTechTree.onClick.RemoveAllListeners();
            btnTutupTechTree.onClick.AddListener(Tutup);
        }

        DaftarkanTombolKartu();

        if (panelTechTree != null)
            panelTechTree.SetActive(false);

        if (BahanManager.Instance != null && !sudahSubscribe)
        {
            BahanManager.Instance.OnBahanBerubah += SegarkanJikaAktif;
            sudahSubscribe = true;
        }
    }

    void OnDestroy()
    {
        if (sudahSubscribe && BahanManager.Instance != null)
        {
            BahanManager.Instance.OnBahanBerubah -= SegarkanJikaAktif;
            sudahSubscribe = false;
        }
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    void DaftarkanTombolKartu()
    {
        foreach (var slot in daftarKartu)
        {
            if (slot == null || slot.tombol == null || slot.bahan == null) continue;

            BahanData targetBahan = slot.bahan;
            slot.tombol.onClick.RemoveAllListeners();
            slot.tombol.onClick.AddListener(() =>
            {
                if (GameManager.Instance != null && GameManager.Instance.BeliBahan(targetBahan))
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
                    PerbaruiTampilan();
                }
            });
        }
    }

    public void Buka()
    {
        if (panelTechTree == null) return;

        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();

        panelTechTree.transform.SetAsLastSibling();
        panelTechTree.SetActive(true);
        Time.timeScale = 0f;
        PerbaruiTampilan();
    }

    public void Tutup()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        if (panelTechTree != null) panelTechTree.SetActive(false);

        bool bukuMasihBuka = BukuResep.Instance != null &&
                             BukuResep.Instance.panelBuku != null &&
                             BukuResep.Instance.panelBuku.activeSelf;
        var pause = FindAnyObjectByType<PauseManager>();
        bool pauseMasihBuka = pause != null && pause.panelPause != null && pause.panelPause.activeSelf;
        Time.timeScale = (bukuMasihBuka || pauseMasihBuka) ? 0f : 1f;
    }

    void SegarkanJikaAktif()
    {
        if (panelTechTree != null && panelTechTree.activeSelf)
            PerbaruiTampilan();
    }

    public void PerbaruiTampilan()
    {
        if (BahanManager.Instance == null || GameManager.Instance == null)
            return;

        int levelToko = GameManager.Instance.LevelSaatIni;
        int expToko = GameManager.Instance.ExpSaatIni;
        int expTarget = GameManager.Instance.ExpTargetLevelSaatIni;
        int uangToko = GameManager.Instance.UangSaatIni;

        if (teksInfoHeader != null)
        {
            string infoExp = levelToko >= GameManager.LEVEL_MAKS ? "MAX" : $"{expToko}/{expTarget} EXP";
            teksInfoHeader.text = $"Level {levelToko}/{GameManager.LEVEL_MAKS} ({infoExp})   |   Uang: Rp {uangToko:N0}";
        }

        // Perbarui header tiap tier
        foreach (var tier in daftarTier)
        {
            if (tier == null) continue;
            bool tierTerbuka = levelToko >= tier.levelMinimum;

            if (tier.bgHeader != null)
            {
                tier.bgHeader.color = tierTerbuka
                    ? new Color(0.84f, 0.74f, 0.58f, 1f)
                    : new Color(0.68f, 0.65f, 0.60f, 1f);
            }

            if (tier.teksJudul != null)
            {
                tier.teksJudul.text = tier.levelMinimum == 0
                    ? "TIER 0 — Bahan Dasar (Gratis)"
                    : (tierTerbuka
                        ? $"TIER {tier.nomorTier} — Level {tier.levelMinimum} (Terbuka)"
                        : $"TIER {tier.nomorTier} — Terkunci (Butuh Level {tier.levelMinimum})");
            }
        }

        // Perbarui tampilan & interaksi tiap kartu bahan
        foreach (var slot in daftarKartu)
        {
            if (slot == null || slot.bahan == null) continue;

            BahanData bahan = slot.bahan;
            bool tierTerbuka = levelToko >= bahan.levelMinimum;
            bool sudahDibeli = BahanManager.Instance.SudahDibeli(bahan);
            bool bisaBeli = BahanManager.Instance.BisaDibeli(bahan, levelToko, uangToko);

            if (slot.latarKartu != null)
            {
                if (sudahDibeli)
                    slot.latarKartu.color = new Color(0.80f, 0.93f, 0.80f, 1f);
                else if (!tierTerbuka)
                    slot.latarKartu.color = new Color(0.76f, 0.74f, 0.72f, 1f);
                else if (bisaBeli)
                    slot.latarKartu.color = new Color(1f, 0.98f, 0.90f, 1f);
                else
                    slot.latarKartu.color = new Color(0.95f, 0.87f, 0.84f, 1f);
            }

            if (slot.ikon != null)
            {
                slot.ikon.sprite = bahan.ikon;
                slot.ikon.color = tierTerbuka ? Color.white : new Color(0.15f, 0.15f, 0.15f, 0.55f);
            }

            if (slot.teksNama != null)
            {
                slot.teksNama.text = tierTerbuka
                    ? CultureInfo.CurrentCulture.TextInfo.ToTitleCase(bahan.id.Replace('_', ' '))
                    : "???";
            }

            if (slot.teksStatus != null)
            {
                if (sudahDibeli)
                {
                    slot.teksStatus.text = "Dimiliki";
                    slot.teksStatus.color = new Color(0.15f, 0.55f, 0.22f, 1f);
                }
                else if (!tierTerbuka)
                {
                    slot.teksStatus.text = $"Terkunci (Lv.{bahan.levelMinimum})";
                    slot.teksStatus.color = new Color(0.35f, 0.35f, 0.35f, 1f);
                }
                else if (bisaBeli)
                {
                    slot.teksStatus.text = $"Beli Rp {bahan.hargaBeli:N0}";
                    slot.teksStatus.color = new Color(0.10f, 0.45f, 0.72f, 1f);
                }
                else
                {
                    slot.teksStatus.text = $"Rp {bahan.hargaBeli:N0} (Uang kurang)";
                    slot.teksStatus.color = new Color(0.75f, 0.20f, 0.20f, 1f);
                }
            }

            if (slot.tombol != null)
                slot.tombol.interactable = tierTerbuka && !sudahDibeli && bisaBeli;
        }
    }
}
