using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Menghitung skor ketepatan bahan dan menentukan grade akhir.
/// 1) AKURASI   : seberapa sesuai racikan dengan pesanan (Skor, ApakahRacikanBerhasil, GradeAkurasi).
///                Dipakai untuk bayaran, reputasi, target harian, dan bintang Buku Resep.
/// 2) KESEHATAN : Grade A-E ditentukan oleh tingkat kesehatan dasar resep yang paling mirip dengan
///                isi gelas (ResepData.gradeKesehatan), turun 1 tingkat jika racikan kurang sempurna.
/// </summary>
public static class GradeCalculator
{
    // =====================================================================
    //  AKURASI (Kesesuaian dengan Pesanan Pelanggan)
    // =====================================================================

    /// <summary>
    /// Skor kemiripan racikan terhadap satu resep (persen, bisa negatif).
    /// Skor = (bahan benar / total bahan resep x 100) - (20 x bahan salah)
    /// </summary>
    public static float Skor(ResepData resep, List<BahanData> dipilih)
    {
        if (resep == null || resep.bahanWajib == null || resep.bahanWajib.Count == 0 || dipilih == null)
            return -100f;

        // Bahan ganda dan null dihitung sekali / diabaikan
        var unik = dipilih.Where(b => b != null).Distinct().ToList();

        int benar = unik.Count(b => resep.bahanWajib.Contains(b));
        int salah = unik.Count - benar;

        return (float)benar / resep.bahanWajib.Count * 100f - 20f * salah;
    }

    /// <summary>Racikan dianggap sesuai pesanan jika skor akurasi minimal 50%.</summary>
    public static bool ApakahRacikanBerhasil(ResepData resep, List<BahanData> dipilih)
    {
        return Skor(resep, dipilih) >= 50f;
    }

    /// <summary>
    /// Grade AKURASI, khusus untuk bintang Buku Resep (A=5, B=4, C=3 bintang).
    /// Dengan ini resep manis/boba tetap bisa dikuasai dan mendapat bintang penuh jika racikannya tepat.
    /// </summary>
    public static char GradeAkurasi(float skor)
    {
        if (skor >= 90f) return 'A';
        if (skor >= 75f) return 'B';
        if (skor >= 50f) return 'C';
        return 'E';
    }

    // =====================================================================
    //  KESEHATAN (Grade Minuman Akhir: A, B, C, D, E)
    // =====================================================================

    /// <summary>
    /// Grade kesehatan dari resep yang PALING MIRIP dengan isi gelas (bukan sekadar resep yang dipesan):
    /// - Cari resep dengan skor kemiripan tertinggi; jika seri, utamakan resep yang dipesan.
    /// - Skor >= 90 : Grade = grade kesehatan dasar resep tersebut.
    /// - 50 <= skor < 90 : Grade turun 1 tingkat (ada kekurangan bahan).
    /// - Skor < 50 terhadap semua resep : campuran rusak, otomatis Grade E.
    /// Dengan begitu racikan yang salah resep tetapi isinya mirip minuman sehat tidak otomatis E,
    /// dan resep yang benar tetapi tidak sehat tidak otomatis A.
    /// </summary>
    public static char Hitung(ResepData dipesan, List<BahanData> dipilih, List<ResepData> semuaResep)
    {
        if (dipilih == null || dipilih.Count == 0) return 'E';

        ResepData mirip = null;
        float terbaik = float.MinValue;

        if (semuaResep != null)
        {
            foreach (var r in semuaResep)
            {
                if (r == null) continue;

                float s = Skor(r, dipilih);
                if (s > terbaik || (Mathf.Approximately(s, terbaik) && r == dipesan))
                {
                    terbaik = s;
                    mirip = r;
                }
            }
        }

        // Tidak mirip resep mana pun: campuran rusak
        if (mirip == null || terbaik < 50f) return 'E';

        char gradeDasar = mirip.GradeKesehatanChar;

        // Racikan tepat sempurna
        if (terbaik >= 90f) return gradeDasar;

        // Ada kekurangan sedikit pada bahan, turun 1 grade
        return TurunkanGrade(gradeDasar, 1);
    }

    /// <summary>Versi lama: hanya mengenali resep yang dipesan (kompatibilitas pemanggil lama).</summary>
    public static char Hitung(ResepData resep, List<BahanData> dipilih)
    {
        return Hitung(resep, dipilih, new List<ResepData> { resep });
    }

    /// <summary>
    /// Menurunkan grade sebanyak n tingkat (paling rendah 'E').
    /// </summary>
    public static char TurunkanGrade(char grade, int tingkat)
    {
        char hasil = char.ToUpper(grade);
        for (int i = 0; i < tingkat; i++)
        {
            if (hasil == 'A') hasil = 'B';
            else if (hasil == 'B') hasil = 'C';
            else if (hasil == 'C') hasil = 'D';
            else if (hasil == 'D') hasil = 'E';
        }
        return hasil;
    }

    /// <summary>Label deskripsi kesehatan berdasarkan grade.</summary>
    public static string LabelKesehatan(char grade)
    {
        switch (char.ToUpper(grade))
        {
            case 'A': return "Sangat Sehat";
            case 'B': return "Sehat";
            case 'C': return "Sedang";
            case 'D': return "Kurang Sehat";
            default:  return "Tidak Sehat";
        }
    }
}