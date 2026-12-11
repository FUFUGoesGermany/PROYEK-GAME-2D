using UnityEngine;

[ExecuteAlways] // hidup di editor juga, jadi ukuran update live saat angka diubah
public class AutoSpriteSize : MonoBehaviour
{
    [Tooltip("Lebar dunia yang diinginkan dalam unit (mis. enemy 2.5, bird 2, bintang 0.8)")]
    [SerializeField] private float targetWidth = 2.5f;
    [SerializeField] private SpriteRenderer sr;

    private void Awake() => Apply();

    private void OnValidate() => Apply();   // ganti angka / ganti sprite di Inspector -> langsung kelihatan

    public void Apply()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;

        float spriteWidth = sr.sprite.bounds.size.x;   // lebar sprite dalam unit lokal (pixel / PPU)
        if (spriteWidth <= 0.0001f) return;

        float s = targetWidth / spriteWidth;
        transform.localScale = new Vector3(s, s, transform.localScale.z);
    }
}