using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Mengatur tampilan visual dan aksi satu kartu slot penyimpanan (Slot 1, 2, atau 3).
/// Digunakan oleh PanelLoadGame di MainMenu.
/// </summary>
public class KartuSlotUI : MonoBehaviour
{
    [Header("Identitas Slot")]
    public int slotId = 1;

    [Header("Container Tampilan")]
    [Tooltip("Panel info yang aktif jika slot sudah ada datanya.")]
    public GameObject containerTerisi;
    [Tooltip("Panel info yang aktif jika slot masih kosong.")]
    public GameObject containerKosong;

    [Header("Teks")]
    public TMP_Text teksNomorSlot;      // Contoh: "SLOT 1"
    public TMP_Text teksHari;           // Contoh: "Hari 3   •   Lv.2"
    public TMP_Text teksStatistik;      // Contoh: "Reputasi: 75%  •  Kesehatan: 80%"
    public TMP_Text teksUangDanResep;   // Contoh: "Uang: Rp 45.000  •  Resep: 4/20"
    public TMP_Text teksWaktuSimpan;    // Contoh: "Tersimpan: 14/11/2026 15:30"

    [Header("Tombol")]
    public Button btnMain;              // Tombol Mainkan / Lanjutkan saat terisi
    public Button btnMulaiBaru;         // Tombol Mulai Baru saat kosong
    public Button btnHapus;             // Tombol Hapus data saat terisi

    private PanelLoadGame manager;

    public void Inisialisasi(PanelLoadGame pManager, int id)
    {
        manager = pManager;
        slotId = id;
        PerbaruiTampilan();
    }

    public void PerbaruiTampilan()
    {
        if (teksNomorSlot != null)
            teksNomorSlot.text = "SLOT " + slotId;

        DataSimpan data;
        bool ada = SaveSystem.Muat(out data, slotId);

        if (ada && data != null)
        {
            if (containerTerisi != null) containerTerisi.SetActive(true);
            if (containerKosong != null) containerKosong.SetActive(false);

            if (teksHari != null)
                teksHari.text = $"Hari {data.hariKe}   •   Lv.{data.level}";

            if (teksStatistik != null)
                teksStatistik.text = $"Reputasi: {Mathf.RoundToInt(data.reputasi)}%   •   Kesehatan: {Mathf.RoundToInt(data.kesehatan)}%";

            if (teksUangDanResep != null)
            {
                string infoResep = data.resepTerbuka > 0 ? $"   •   Resep: {data.resepTerbuka}/20" : "";
                teksUangDanResep.text = $"Uang: Rp {data.uang:N0}{infoResep}";
            }

            if (teksWaktuSimpan != null)
            {
                teksWaktuSimpan.text = string.IsNullOrEmpty(data.tanggalSimpan)
                    ? ""
                    : $"Tersimpan: {data.tanggalSimpan}";
            }

            btnMain = PasangAksi(btnMain, "main", () =>
            {
                Debug.Log($"[KartuSlotUI] Klik MAINKAN slot {slotId}. manager ada? {manager != null}");
                if (manager != null) manager.MuatSlot(slotId);
            });

            btnHapus = PasangAksi(btnHapus, "hapus", () =>
            {
                Debug.Log($"[KartuSlotUI] Klik HAPUS slot {slotId}. manager ada? {manager != null}");
                if (manager != null) manager.MintaHapusSlot(slotId);
            });
        }
        else
        {
            if (containerTerisi != null) containerTerisi.SetActive(false);
            if (containerKosong != null) containerKosong.SetActive(true);

            if (btnMain != null) btnMain.gameObject.SetActive(false);
            if (btnHapus != null) btnHapus.gameObject.SetActive(false);

            btnMulaiBaru = PasangAksi(btnMulaiBaru, "mulai", () =>
            {
                Debug.Log($"[KartuSlotUI] Klik MULAI BARU slot {slotId}. manager ada? {manager != null}");
                if (manager != null) manager.MulaiBaruSlot(slotId);
            });
        }
    }

    /// <summary>
    /// Memasang aksi ke tombol referensi DAN semua tombol di dalam kartu ini yang namanya
    /// mengandung kata kunci. Dengan begitu aksi tetap jalan walau referensi di Inspector keliru.
    /// </summary>
    Button PasangAksi(Button referensi, string kataKunci, UnityAction aksi)
    {
        var kandidat = new List<Button>();
        if (referensi != null) kandidat.Add(referensi);

        foreach (var b in GetComponentsInChildren<Button>(true))
        {
            if (b != null && b != referensi && b.name.ToLower().Contains(kataKunci))
                kandidat.Add(b);
        }

        if (kandidat.Count == 0)
        {
            Debug.LogWarning($"[KartuSlotUI] Slot {slotId}: tombol '{kataKunci}' tidak ditemukan di dalam kartu.", this);
            return referensi;
        }

        foreach (var b in kandidat)
        {
            b.gameObject.SetActive(true);
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(aksi);
        }

        return kandidat[0];
    }
}