using UnityEngine;

/// <summary>
/// Data satu bahan (teh, air, gula, dst).
/// Buat lewat: klik kanan folder Data/Bahan -> Create -> DrinkWho -> Bahan
/// </summary>
[CreateAssetMenu(fileName = "Bahan_", menuName = "DrinkWho/Bahan")]
public class BahanData : ScriptableObject
{
    [Tooltip("Nama pendek bahan, contoh: teh")]
    public string id;

    [Tooltip("Gambar bahan dari folder Aset-Game/Bahan")]
    public Sprite ikon;

    [Header("Sistem Unlock (Tech Tree)")]
    [Tooltip("Level minimal toko agar bahan ini bisa dibeli")]
    public int levelMinimum = 0;

    [Tooltip("Harga beli bahan menggunakan uang")]
    public int hargaBeli = 0;

    [Tooltip("Centang jika bahan langsung didapat di awal permainan (Tier 0)")]
    public bool tersediaDiAwal = false;

    [Header("Sistem Stok")]
    [Tooltip("Jumlah stok awal saat game baru dimulai atau bahan baru dibeli")]
    public int stokAwal = 10;

    [Tooltip("Batas maksimal stok yang bisa disimpan")]
    public int stokMaks = 30;

    [Tooltip("Jumlah stok yang didapat per satu kali isi ulang (restock)")]
    public int jumlahPerRestock = 10;

    [Tooltip("Biaya isi ulang stok (0 = otomatis dihitung dari harga beli)")]
    public int hargaRestock = 0;

    public int HargaRestockEfektif => hargaRestock > 0
        ? hargaRestock
        : (tersediaDiAwal ? 3000 : Mathf.Clamp(hargaBeli / 3, 3000, 12000));
}