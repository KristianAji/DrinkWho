using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pasang di tiap kartu minuman (Kartu1 sampai Kartu6) di halaman kiri Buku Resep.
/// Anak objek dicari otomatis lewat nama: Ikon, Gembok, Bintang (berisi 5 Image),
/// Nama, Status (berisi TeksStatus), dan Sorot.
/// </summary>
[RequireComponent(typeof(Button))]
public class KartuBuku : MonoBehaviour
{
    Image latar, ikon, gembok, status, sorot;
    TMP_Text nama, teksStatus;
    Image[] bintang = new Image[0];
    Button tombol;
    bool siap;

    static readonly Color WarnaTeksTerbuka = new Color32(59, 36, 18, 255);
    static readonly Color WarnaTeksTerkunci = new Color32(232, 222, 205, 255);
    static readonly Color WarnaKartuTerkunci = new Color(0.55f, 0.47f, 0.43f, 1f);
    static readonly Color WarnaIkonTerkunci = new Color(0.22f, 0.18f, 0.16f, 1f);

    void Siapkan()
    {
        if (siap) return;
        siap = true;

        latar = GetComponent<Image>();
        tombol = GetComponent<Button>();
        ikon = AmbilImage("Ikon");
        gembok = AmbilImage("Gembok");
        status = AmbilImage("Status");
        sorot = AmbilImage("Sorot");

        var tNama = transform.Find("Nama");
        if (tNama != null) nama = tNama.GetComponent<TMP_Text>();

        if (status != null)
        {
            var tStatus = status.transform.Find("TeksStatus");
            if (tStatus != null) teksStatus = tStatus.GetComponent<TMP_Text>();
        }

        var tBintang = transform.Find("Bintang");
        if (tBintang != null)
        {
            var daftar = new List<Image>();
            foreach (Transform anak in tBintang)
            {
                var img = anak.GetComponent<Image>();
                if (img != null) daftar.Add(img);
            }
            bintang = daftar.ToArray();
        }

        if (ikon == null || nama == null || status == null)
            Debug.LogWarning("KartuBuku pada " + name + ": anak objek Ikon / Nama / Status tidak lengkap.");
    }

    Image AmbilImage(string namaAnak)
    {
        var t = transform.Find(namaAnak);
        return t == null ? null : t.GetComponent<Image>();
    }

    public Button Tombol
    {
        get
        {
            Siapkan();
            return tombol;
        }
    }

    public void Tampil(ResepData resep, bool terbuka, int jumlahBintang, bool dipilih,
                       Sprite bintangPenuh, Sprite bintangKosong,
                       Sprite spriteTerbuka, Sprite spriteTerkunci)
    {
        Siapkan();
        gameObject.SetActive(true);

        if (latar != null) latar.color = terbuka ? Color.white : WarnaKartuTerkunci;

        if (ikon != null)
        {
            ikon.sprite = resep.gambarMinuman;
            ikon.preserveAspect = true;
            ikon.color = terbuka ? Color.white : WarnaIkonTerkunci;
        }

        if (gembok != null) gembok.gameObject.SetActive(!terbuka);

        if (nama != null)
        {
            nama.text = resep.namaMinuman;
            nama.color = terbuka ? WarnaTeksTerbuka : WarnaTeksTerkunci;
        }

        for (int i = 0; i < bintang.Length; i++)
        {
            if (bintang[i] == null) continue;
            bintang[i].gameObject.SetActive(terbuka);
            bintang[i].sprite = i < jumlahBintang ? bintangPenuh : bintangKosong;
        }

        if (status != null)
        {
            Sprite s = terbuka ? spriteTerbuka : spriteTerkunci;
            if (s != null) status.sprite = s;
        }
        if (teksStatus != null) teksStatus.text = terbuka ? "TERBUKA" : "TERKUNCI";

        if (sorot != null) sorot.gameObject.SetActive(dipilih);
    }
}