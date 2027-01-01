using UnityEngine;

public enum CollectibleType { Star, Food, SkillBoost, SkillShield }

public class Collectible : MonoBehaviour
{
    // Event statis: dipanggil tiap pickup, didengarkan GameplaySFXDirector
    public static event System.Action<CollectibleType> OnPicked;

    [SerializeField] private CollectibleType type = CollectibleType.Star;

    [Header("Skill Settings")]
    [SerializeField] private float boostMultiplier = 1.6f;
    [SerializeField] private float boostDuration = 3f;
    [SerializeField] private float shieldDuration = 4f;

    private static string LabelFor(CollectibleType type)
    {
        switch (type)
        {
            case CollectibleType.Food:        return "+1";
            case CollectibleType.Star:        return "+★";
            case CollectibleType.SkillBoost:  return "BOOST!";
            case CollectibleType.SkillShield: return "SHIELD!";
            default: return string.Empty;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var bird = other.GetComponent<BirdController>();
        if (bird == null) return;

        switch (type)
        {
            case CollectibleType.Star:
                if (CollectibleManager.Instance != null) CollectibleManager.Instance.AddStar();
                break;

            case CollectibleType.Food:
                if (CollectibleManager.Instance != null) CollectibleManager.Instance.AddFood();
                break;

            case CollectibleType.SkillBoost:
                var ws = FindFirstObjectByType<WorldScroller>();
                if (ws != null) ws.TriggerBoost(boostMultiplier, boostDuration);
                bird.ActivateBoostVisual(boostDuration);
                break;

            case CollectibleType.SkillShield:
                bird.ActivateShield(shieldDuration);
                break;
        }

        OnPicked?.Invoke(type);
        FloatingPickupText.Show(transform.position, LabelFor(type));
        Destroy(gameObject);
    }
}   