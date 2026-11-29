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
}