using UnityEngine;

public class CollectibleManager : MonoBehaviour
{
    public static CollectibleManager Instance;

    private int starCount;
    private int foodTotal;
    private int foodThisLevel;

    public int FoodThisLevel => foodThisLevel;
    public int StarCount => starCount;
    public int FoodTotal => foodTotal;

    void Awake()
    {   
        Instance = this;
        foodTotal = SaveSystem.Data.food;
        ResetForLevel();   // reset explicit
    }

    // DIPANGGIL DI AWAL LEVEL (GameManager state Calibration atau LevelLoader)
    public void ResetForLevel()
    {
        foodThisLevel = 0;
        starCount = 0;
        Debug.Log($"[Collectible] Counter level direset. Total dompet: {foodTotal}");
    }

    public void AddStar()
    {
        starCount++;
        Debug.Log($"[Collectible] Bintang: {starCount}/3");
    }

    public void AddFood()
    {
        foodThisLevel++;
        foodTotal++;
        SaveSystem.Data.food = foodTotal;
        SaveSystem.Save();
        Debug.Log($"[Collectible] +1 makanan | Level ini: {foodThisLevel} | Total dompet: {foodTotal}");
    }
}