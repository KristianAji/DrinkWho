using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Data satu resep minuman beserta hint dan manfaat kesehatannya.
/// Buat lewat: klik kanan folder Data/Resep -> Create -> DrinkWho -> Resep
/// </summary>
[CreateAssetMenu(fileName = "Resep_", menuName = "DrinkWho/Resep")]
public class ResepData : ScriptableObject
{
    public enum TingkatKesehatan
    {
        A, // Paling Sehat (Alami, vitamin tinggi, tanpa gula tambahan)
        B, // Sehat (Kaya antioksidan, kalsium, pemanis alami)
        C, // Sedang (Bernutrisi tapi ada gula/olahan sedang)
        D, // Kurang Sehat (Tinggi kalori & gula berlebih)
        E  // Paling Tidak Sehat (Tinggi gula olahan & lemak jenuh)
    }

    public string namaMinuman;
    public Sprite gambarMinuman;

    [Tooltip("Grade kesehatan minuman: A (Paling Sehat) s.d. E (Paling Tidak Sehat).")]
    public TingkatKesehatan gradeKesehatan = TingkatKesehatan.A;

    /// <summary>
    /// Karakter grade kesehatan ('A', 'B', 'C', 'D', 'E')
    /// </summary>
    public char GradeKesehatanChar => gradeKesehatan.ToString()[0];

    [Tooltip("Bahan yang harus ada di racikan")]
    public List<BahanData> bahanWajib = new List<BahanData>();

    [TextArea] public string hintMudah;
    [TextArea] public string hintSedang;
    [TextArea] public string hintSulit;

    [Tooltip("Ditampilkan di Buku Resep pada bagian Manfaat Kesehatan.")]
    [TextArea] public string manfaatKesehatan;

    /// <summary>
    /// Ambil hint sesuai tingkat kesulitan (1 = mudah, 2 = sedang, 3 = sulit).
    /// Kalau hint tingkat itu kosong, otomatis turun ke tingkat yang lebih mudah.
    /// </summary>
    public string AmbilHint(int tingkat)
    {
        if (tingkat >= 3 && !string.IsNullOrWhiteSpace(hintSulit)) return hintSulit;
        if (tingkat >= 2 && !string.IsNullOrWhiteSpace(hintSedang)) return hintSedang;
        return hintMudah;
    }
}