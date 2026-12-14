using UnityEngine;

[CreateAssetMenu(fileName = "NewSkin", menuName = "FlapFufu/Skin Data")]
public class SkinData : ScriptableObject
{
    [Header("Identitas")]
    public string skinId;       // Contoh: "default", "blue_bird", "golden"
    public string skinName;     // Contoh: "Fufu Asli", "Fufu Es", "Fufu Emas"
    public int price;           // Harga dalam makanan (0 untuk default)
    public bool isDefault;      // Centang untuk skin bawaan

    [Header("Visual (Kosongkan untuk pakai Tint/Warna)")]
    public Sprite[] idleFrames;
    public Sprite[] flapFrames;
    public Sprite diveFrame;

    [Header("Fallback Tint (Warna)")]
    [Tooltip("Diaplikasikan ke SpriteRenderer. Pakai putih jika menggunakan sprite art asli.")]
    public Color tintColor = Color.white;
}