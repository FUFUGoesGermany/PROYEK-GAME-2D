using UnityEngine;

public class CollectibleManager : MonoBehaviour
{
    public static CollectibleManager Instance;

    private int starCount;
    private int foodTotal;

    void Awake()
    {
        Instance = this;
        starCount = 0;
        foodTotal = SaveSystem.Data.food;
    }

    public int StarCount => starCount;
    public int FoodTotal => foodTotal;

    public void AddStar()
    {
        starCount++;
        Debug.Log($"[Collectible] Bintang: {starCount}/3");
    }

    public void AddFood()
    {
        foodTotal++;
        SaveSystem.Data.food = foodTotal;
        SaveSystem.Save();
        Debug.Log($"[Collectible] Makanan: {foodTotal}");
    }
}