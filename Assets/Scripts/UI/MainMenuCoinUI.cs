using UnityEngine;
using TMPro;

public class MainMenuCoinUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI coinText;

    private void OnEnable() => Refresh();

    public void Refresh()
    {
        if (coinText != null) coinText.text = $": {SaveSystem.Data.food}";
    }
}