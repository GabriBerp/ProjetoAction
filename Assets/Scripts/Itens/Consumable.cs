using UnityEngine;

public class Consumable : MonoBehaviour, IUsable
{
    [SerializeField] private int healAmount;
    [SerializeField] private float useCooldown = 0.5f; // preserved for existing serialized objects
    private bool consumed;
    public int HealAmount => healAmount > 0 ? healAmount : gameObject.name.StartsWith("Cheese") ? 35 : gameObject.name.StartsWith("Cookie") ? 20 : 8;
    public bool Consumed => consumed;
    public void Use()
    {
        // Debug.Log("Se alimentando");
        // funciona unicamente pro Inimigo
        var health = GetComponentInParent<Health>();
        // Debug.Log("Achou: " + health);
        if (health == null)
        {
            // se não retornou health dessa forma, possivelmente é o player.
            var player = GameObject.FindWithTag("Player");
            health = player.GetComponent<Health>();
            // Debug.Log("Achou na segunda vez: " + health);
        }
        if (consumed || health == null || health.IsDead) return;
        consumed = true;
        FeedbackPopups.Sound("Eat", transform.position);
        health.Heal(HealAmount);
        if (gameObject.name.StartsWith("Cheese")) health.ApplyEffect(Effects.Satiated, 5f);
        else if (gameObject.name.StartsWith("Cookie")) health.ApplyEffect(Effects.Agitated, 5f);
        else if (gameObject.name.StartsWith("Medicine"))
        {
            health.RemoveEffect(Effects.Tetanus);
            health.RemoveEffect(Effects.Poisoned);
            health.RemoveEffect(Effects.RatFever);
        }
        Destroy(gameObject);
    }
}

