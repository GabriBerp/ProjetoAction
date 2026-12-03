using UnityEngine;

public class Consumable : MonoBehaviour, IUsable
{
    [Header("Cura")]
    [Tooltip("Quantidade de vida recuperada ao usar. 0 = nao cura (item utilitario).")]
    [SerializeField] private int healAmount = 0;

    [Header("Susto")]
    [Tooltip("Segundos de recuperacao antes de poder usar o proximo item.")]
    [SerializeField] private float useCooldown = 0.5f;

    private float nextUseTime;

    public int HealAmount => healAmount;

    public void Use()
    {
        if (Time.time < nextUseTime) return;

        var health = GetComponentInParent<Health>();
        if (health != null && healAmount > 0)
        {
            health.Heal(healAmount);
        }

        nextUseTime = Time.time + useCooldown;
    }
}
