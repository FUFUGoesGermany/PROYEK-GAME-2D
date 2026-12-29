using UnityEngine;
using TMPro;

public class HUDCounterUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TextMeshProUGUI starText;
    [SerializeField] private TextMeshProUGUI foodText;

    private int _lastStar = -1;
    private int _lastFood = -1;

    private void Update()
    {
        var cm = CollectibleManager.Instance;
        if (cm == null) return;

        if (cm.StarCount != _lastStar)
        {
            _lastStar = cm.StarCount;
            if (starText != null) starText.text = $"{_lastStar}/3";
        }

        if (cm.FoodThisLevel != _lastFood)
        {
            _lastFood = cm.FoodThisLevel;
            if (foodText != null) foodText.text = $"{_lastFood}";
        }
    }
}