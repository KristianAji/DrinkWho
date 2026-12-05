using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mengelola tampilan modal Pencapaian (Achievement) di MainMenu.
/// Seluruh elemen visual sudah terpasang langsung di MainMenu.unity.
/// </summary>
public class AchievementUI : MonoBehaviour
{
    [Serializable]
    public class SlotPencapaian
    {
        public Image bgKartu;
        public Image bgBadge;
        public TMP_Text teksBadge;
        public TMP_Text teksJudul;
        public TMP_Text teksDeskripsi;
        public Image barProgresFill;
        public TMP_Text teksProgres;
    }

    [Header("Kontrol Main Menu")]
    public Button btnBukaPencapaian;
    public TMP_Text teksBtnPencapaian;
    public GameObject panelPencapaian;
    public Button btnTutupPencapaian;
    public TMP_Text teksRingkasanTotal;

    [Header("Daftar 8 Kartu Pencapaian")]
    public SlotPencapaian[] daftarSlot;

    static readonly Color WarnaKartuTerbuka = new Color(0.90f, 1f, 0.92f, 1f);
    static readonly Color WarnaKartuTerkunci = Color.white;
    static readonly Color WarnaBadgeTerbuka = new Color(0.18f, 0.56f, 0.36f, 1f);
    static readonly Color WarnaBadgeTerkunci = new Color(0.66f, 0.62f, 0.57f, 1f);
    static readonly Color WarnaBarTerbuka = new Color(0.18f, 0.58f, 0.38f, 1f);
    static readonly Color WarnaBarProses = new Color(0.88f, 0.62f, 0.18f, 1f);

    void Start()
    {
        if (panelPencapaian != null)
            panelPencapaian.SetActive(false);

        if (btnBukaPencapaian != null)
        {
            btnBukaPencapaian.onClick.RemoveAllListeners();
            btnBukaPencapaian.onClick.AddListener(BukaPanel);
        }

        if (btnTutupPencapaian != null)
        {
            btnTutupPencapaian.onClick.RemoveAllListeners();
            btnTutupPencapaian.onClick.AddListener(TutupPanel);
        }

        SegarkanTampilan();
    }

    public void BukaPanel()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        SegarkanTampilan();
        if (panelPencapaian != null) panelPencapaian.SetActive(true);
    }

    public void TutupPanel()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PutarSuaraKlik();
        if (panelPencapaian != null) panelPencapaian.SetActive(false);
    }

    public void SegarkanTampilan()
    {
        var daftar = AchievementManager.Daftar;
        int terbuka = AchievementManager.HitungTerbuka();

        if (teksBtnPencapaian != null)
            teksBtnPencapaian.text = "Pencapaian";

        if (teksRingkasanTotal != null)
            teksRingkasanTotal.text = $"{terbuka} / {daftar.Length} Tercapai";

        if (daftarSlot == null) return;

        int jumlah = Mathf.Min(daftar.Length, daftarSlot.Length);
        for (int i = 0; i < jumlah; i++)
        {
            var data = daftar[i];
            var slot = daftarSlot[i];
            if (slot == null) continue;

            int prog = Mathf.Clamp(AchievementManager.AmbilProgres(data.id), 0, data.target);
            bool selesai = prog >= data.target;
            float rasio = data.target > 0 ? Mathf.Clamp01(prog / (float)data.target) : 0f;

            if (slot.bgKartu != null)
                slot.bgKartu.color = selesai ? WarnaKartuTerbuka : WarnaKartuTerkunci;

            if (slot.bgBadge != null)
                slot.bgBadge.color = selesai ? WarnaBadgeTerbuka : WarnaBadgeTerkunci;

            if (slot.teksBadge != null)
                slot.teksBadge.text = selesai ? "TERCAPAI" : "PROSES";

            if (slot.teksJudul != null)
                slot.teksJudul.text = data.judul;

            if (slot.teksDeskripsi != null)
                slot.teksDeskripsi.text = data.deskripsi;

            if (slot.barProgresFill != null)
            {
                slot.barProgresFill.fillAmount = rasio;
                slot.barProgresFill.color = selesai ? WarnaBarTerbuka : WarnaBarProses;
            }

            if (slot.teksProgres != null)
            {
                if (data.formatRupiah)
                    slot.teksProgres.text = $"Rp {prog:N0} / Rp {data.target:N0}".Replace(',', '.');
                else
                    slot.teksProgres.text = $"{prog} / {data.target}";
            }
        }
    }
}
