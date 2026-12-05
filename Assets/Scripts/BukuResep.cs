using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mengatur layar Buku Resep & Ensiklopedia.
/// Pasang di objek kosong "BukuResepManager" (di luar Canvas, selalu aktif).
/// Objek-objek di dalam PanelBuku dicari otomatis lewat NAMA, jadi nama objeknya harus persis.
/// </summary>
public class BukuResep : MonoBehaviour
{
    [Header("Panel")]
    [Tooltip("Objek PanelBuku (induk seluruh tampilan buku). Boleh nonaktif di awal.")]
    public GameObject panelBuku;

    [Header("Data")]
    [Tooltip("Kosong = otomatis memakai daftar resep di GameManager.")]
    public List<ResepData> daftar = new List<ResepData>();

    [Header("Sprite")]
    public Sprite bintangPenuh;
    public Sprite bintangKosong;
    public Sprite statusTerbuka;
    public Sprite statusTerkunci;

    [Header("Uji")]
    [Tooltip("Centang untuk melihat semua resep sebagai TERBUKA (untuk menguji tampilan). Matikan di versi akhir.")]
    public bool bukaSemuaUntukUji = false;

    // ---- referensi (dicari otomatis) ----
    KartuBuku[] kartu = new KartuBuku[0];
    TMP_Text teksHalamanKiri, teksHalamanKanan, namaDetail, teksManfaat, teksPetunjuk, teksTerkunci;
    Button btnSebelum, btnBerikut, btnTutup;
    GameObject panelIsi;
    Image ikonBesar;
    Image[] bintangDetail = new Image[0];
    Transform[] itemBahan = new Transform[0];
    HorizontalLayoutGroup daftarBahanLayout;

    public static BukuResep Instance { get; private set; }

    int halaman;
    int terpilih;
    bool terikat;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;
        Ikat();
    }

    void Start()
    {
        // Pastikan buku resep selalu tertutup saat permainan dimulai / di-resume
        Tutup();
    }

    void OnDisable()
    {
        PulihkanTimeScale();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        PulihkanTimeScale();
    }

    void PulihkanTimeScale()
    {
        bool techTreeMasihBuka = TechTreeUI.Instance != null &&
                                 TechTreeUI.Instance.panelTechTree != null &&
                                 TechTreeUI.Instance.panelTechTree.activeSelf;
        var pause = FindAnyObjectByType<PauseManager>();
        bool pauseMasihBuka = pause != null && pause.panelPause != null && pause.panelPause.activeSelf;
        bool tugasMasihBuka = TugasUI.Instance != null && TugasUI.Instance.SedangTerbuka;
        Time.timeScale = (techTreeMasihBuka || pauseMasihBuka || tugasMasihBuka) ? 0f : 1f;
    }

    // =====================================================================
    //  Buka dan tutup
    // =====================================================================
    /// <summary>
    /// Membuka buku resep dari mana saja (kasir atau dapur).
    /// </summary>
    public static void BukaBuku()
    {
        if (Instance != null)
        {
            Instance.Buka();
        }
        else
        {
            var b = FindAnyObjectByType<BukuResep>();
            if (b != null) b.Buka();
        }
    }

    // Dipasang di OnClick tombol buku (HUD kasir / Dapur)
    public void Buka()
    {
        Ikat();
        if (panelBuku == null) return;

        var data = Daftar();
        int perHalaman = Mathf.Max(1, kartu.Length);

        terpilih = IndeksPertamaTerbuka(data);
        halaman = terpilih / perHalaman;

        Time.timeScale = 0f; // permainan berhenti sementara

        PastikanCanvasDiAtas();
        panelBuku.transform.SetAsLastSibling();
        panelBuku.SetActive(true);
        Segarkan();
    }

    void PastikanCanvasDiAtas()
    {
        if (panelBuku == null) return;
        var c = panelBuku.GetComponent<Canvas>();
        if (c == null) c = panelBuku.AddComponent<Canvas>();
        c.overrideSorting = true;
        c.sortingOrder = 50;

        if (panelBuku.GetComponent<GraphicRaycaster>() == null)
            panelBuku.AddComponent<GraphicRaycaster>();
    }

    public void Tutup()
    {
        if (panelBuku != null) panelBuku.SetActive(false);
        PulihkanTimeScale();
    }

    public void Sebelum()
    {
        halaman--;
        terpilih = Mathf.Max(0, halaman) * Mathf.Max(1, kartu.Length);
        Segarkan();
    }

    public void Berikut()
    {
        halaman++;
        terpilih = halaman * Mathf.Max(1, kartu.Length);
        Segarkan();
    }

    void PilihSlot(int slot)
    {
        var data = Daftar();
        int idx = halaman * Mathf.Max(1, kartu.Length) + slot;
        if (idx < 0 || idx >= data.Count) return;

        terpilih = idx;
        Segarkan();
    }

    // =====================================================================
    //  Tampilan
    // =====================================================================
    void Segarkan()
    {
        var data = Daftar();
        int perHalaman = Mathf.Max(1, kartu.Length);
        int jumlahHalaman = Mathf.Max(1, Mathf.CeilToInt(data.Count / (float)perHalaman));
        halaman = Mathf.Clamp(halaman, 0, jumlahHalaman - 1);

        for (int i = 0; i < kartu.Length; i++)
        {
            int idx = halaman * perHalaman + i;
            if (idx >= data.Count || data[idx] == null)
            {
                kartu[i].gameObject.SetActive(false);
                continue;
            }

            var r = data[idx];
            kartu[i].Tampil(r, EstTerbuka(r), JumlahBintang(r), idx == terpilih,
                            bintangPenuh, bintangKosong, statusTerbuka, statusTerkunci);
        }

        if (teksHalamanKiri != null) teksHalamanKiri.text = (halaman * 2 + 1).ToString();
        if (teksHalamanKanan != null) teksHalamanKanan.text = (halaman * 2 + 2).ToString();
        if (btnSebelum != null) btnSebelum.gameObject.SetActive(halaman > 0);
        if (btnBerikut != null) btnBerikut.gameObject.SetActive(halaman < jumlahHalaman - 1);

        TampilkanDetail(data);
    }

    void TampilkanDetail(List<ResepData> data)
    {
        ResepData r = (terpilih >= 0 && terpilih < data.Count) ? data[terpilih] : null;
        bool buka = r != null && EstTerbuka(r);

        if (panelIsi != null) panelIsi.SetActive(buka);

        if (teksTerkunci != null)
        {
            teksTerkunci.gameObject.SetActive(!buka);
            teksTerkunci.text = r == null
                ? "Pilih minuman di halaman kiri."
                : "Resep ini belum ditemukan.\nLayani pelanggan dengan minuman ini untuk membukanya.";
        }

        if (!buka) return;

        if (ikonBesar != null)
        {
            ikonBesar.sprite = r.gambarMinuman;
            ikonBesar.preserveAspect = true;
        }

        if (namaDetail != null)
        {
            char g = r.GradeKesehatanChar;
            namaDetail.text = r.namaMinuman + "  <size=70%><color=" + WarnaGrade(g) + ">(" + g + " - " + GradeCalculator.LabelKesehatan(g) + ")</color></size>";
        }

        int jb = JumlahBintang(r);
        for (int i = 0; i < bintangDetail.Length; i++)
        {
            if (bintangDetail[i] != null)
                bintangDetail[i].sprite = i < jb ? bintangPenuh : bintangKosong;
        }

        if (r.bahanWajib != null && r.bahanWajib.Count > 0 && daftarBahanLayout != null)
        {
            daftarBahanLayout.spacing = r.bahanWajib.Count >= 5 ? 4f : (r.bahanWajib.Count >= 4 ? 12f : 25f);
        }

        for (int i = 0; i < itemBahan.Length; i++)
        {
            var item = itemBahan[i];
            if (item == null) continue;

            bool ada = r.bahanWajib != null && i < r.bahanWajib.Count && r.bahanWajib[i] != null;
            item.gameObject.SetActive(ada);
            if (!ada) continue;

            var bahan = r.bahanWajib[i];

            var tIkon = item.Find("Ikon");
            if (tIkon != null)
            {
                var img = tIkon.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = bahan.ikon;
                    img.preserveAspect = true;
                }
            }

            var tNama = item.Find("Nama");
            if (tNama != null)
            {
                var t = tNama.GetComponent<TMP_Text>();
                if (t != null) t.text = NamaRapi(bahan.id);
            }

            var tPlus = item.Find("Plus");
            if (tPlus != null) tPlus.gameObject.SetActive(i < r.bahanWajib.Count - 1);
        }

        if (teksManfaat != null)
            teksManfaat.text = string.IsNullOrWhiteSpace(r.manfaatKesehatan) ? "-" : r.manfaatKesehatan;

        if (teksPetunjuk != null) teksPetunjuk.text = BuatPetunjuk(r);
    }

    string BuatPetunjuk(ResepData r)
    {
        var sb = new StringBuilder();
        TambahPetunjuk(sb, r.hintMudah);
        TambahPetunjuk(sb, r.hintSedang);
        TambahPetunjuk(sb, r.hintSulit);
        return sb.Length == 0 ? "-" : sb.ToString().TrimEnd();
    }

    static void TambahPetunjuk(StringBuilder sb, string hint)
    {
        if (string.IsNullOrWhiteSpace(hint)) return;
        sb.AppendLine("\u201C" + hint.Trim() + "\u201D");
    }

    static string NamaRapi(string id)
    {
        if (string.IsNullOrEmpty(id)) return "";
        string[] kata = id.Replace('_', ' ').Split(' ');
        for (int i = 0; i < kata.Length; i++)
        {
            if (kata[i].Length > 0)
                kata[i] = char.ToUpper(kata[i][0]) + kata[i].Substring(1).ToLower();
        }
        return string.Join(" ", kata);
    }

    // =====================================================================
    //  Data
    // =====================================================================
    List<ResepData> Daftar()
    {
        if (daftar != null && daftar.Count > 0) return daftar;

        var gm = FindAnyObjectByType<GameManager>();
        if (gm != null && gm.semuaResep != null) return gm.semuaResep;

        return new List<ResepData>();
    }

    bool EstTerbuka(ResepData r)
    {
        return bukaSemuaUntukUji || KemajuanResep.Terbuka(r);
    }

    int JumlahBintang(ResepData r)
    {
        int b = KemajuanResep.Bintang(r);
        if (b == 0 && bukaSemuaUntukUji) b = 4;
        return b;
    }

    int IndeksPertamaTerbuka(List<ResepData> data)
    {
        for (int i = 0; i < data.Count; i++)
        {
            if (data[i] != null && EstTerbuka(data[i])) return i;
        }
        return 0;
    }

    // =====================================================================
    //  Mengikat objek UI lewat nama
    // =====================================================================
    void Ikat()
    {
        if (terikat) return;

        if (panelBuku == null)
        {
            Debug.LogError("BukuResep: kolom Panel Buku belum diisi.");
            return;
        }

        terikat = true;

        var hilang = new List<string>();
        Transform root = panelBuku.transform;

        var grid = CariAnak(root, "GridKartu", hilang);
        if (grid != null) kartu = grid.GetComponentsInChildren<KartuBuku>(true);
        else kartu = new KartuBuku[0];

        for (int i = 0; i < kartu.Length; i++)
        {
            int slot = i;
            var b = kartu[i].Tombol;
            if (b != null)
            {
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(() => PilihSlot(slot));
            }
        }
        if (kartu.Length == 0) hilang.Add("Kartu (komponen KartuBuku di dalam GridKartu)");

        teksHalamanKiri = CariTeks(root, "TeksHalamanKiri", hilang);
        teksHalamanKanan = CariTeks(root, "TeksHalamanKanan", hilang);
        namaDetail = CariTeks(root, "NamaDetail", hilang);
        teksManfaat = CariTeks(root, "TeksManfaat", hilang);
        teksPetunjuk = CariTeks(root, "TeksPetunjuk", hilang);
        teksTerkunci = CariTeks(root, "TeksTerkunci", hilang);

        btnSebelum = CariTombol(root, "BtnSebelum", Sebelum, hilang);
        btnBerikut = CariTombol(root, "BtnBerikut", Berikut, hilang);
        btnTutup = CariTombol(root, "BtnTutup", Tutup, hilang);

        var tIsi = CariAnak(root, "PanelIsi", hilang);
        if (tIsi != null) panelIsi = tIsi.gameObject;

        var tIkon = CariAnak(root, "IkonBesar", hilang);
        if (tIkon != null) ikonBesar = tIkon.GetComponent<Image>();

        var tBintang = CariAnak(root, "BintangDetail", hilang);
        if (tBintang != null)
        {
            var list = new List<Image>();
            foreach (Transform anak in tBintang)
            {
                var img = anak.GetComponent<Image>();
                if (img != null) list.Add(img);
            }
            bintangDetail = list.ToArray();
        }

        var tBahan = CariAnak(root, "DaftarBahan", hilang);
        if (tBahan != null)
        {
            daftarBahanLayout = tBahan.GetComponent<HorizontalLayoutGroup>();
            var list = new List<Transform>();
            foreach (Transform anak in tBahan) list.Add(anak);
            while (list.Count > 0 && list.Count < 5)
            {
                var ekstra = Instantiate(list[0].gameObject, tBahan, false);
                ekstra.name = "ItemBahan" + (list.Count + 1);
                list.Add(ekstra.transform);
            }
            itemBahan = list.ToArray();
        }

        if (hilang.Count > 0)
            Debug.LogWarning("BukuResep: objek ini tidak ditemukan di dalam PanelBuku (cek penulisan namanya): " +
                             string.Join(", ", hilang));
    }

    static Transform Cari(Transform induk, string nama)
    {
        foreach (Transform anak in induk)
        {
            if (anak.name == nama) return anak;
            var hasil = Cari(anak, nama);
            if (hasil != null) return hasil;
        }
        return null;
    }

    static Transform CariAnak(Transform root, string nama, List<string> hilang)
    {
        var t = Cari(root, nama);
        if (t == null) hilang.Add(nama);
        return t;
    }

    static TMP_Text CariTeks(Transform root, string nama, List<string> hilang)
    {
        var t = CariAnak(root, nama, hilang);
        return t == null ? null : t.GetComponent<TMP_Text>();
    }

    static Button CariTombol(Transform root, string nama, UnityEngine.Events.UnityAction aksi, List<string> hilang)
    {
        var t = CariAnak(root, nama, hilang);
        if (t == null) return null;

        var b = t.GetComponent<Button>();
        if (b != null)
        {
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(aksi);
        }
        return b;
    }

    string WarnaGrade(char grade)
    {
        switch (char.ToUpper(grade))
        {
            case 'A': return "#3E9B4F"; // hijau
            case 'B': return "#7BA83A"; // hijau muda
            case 'C': return "#D9992B"; // kuning
            case 'D': return "#D9692B"; // oranye
            default:  return "#C0392B"; // merah
        }
    }
}