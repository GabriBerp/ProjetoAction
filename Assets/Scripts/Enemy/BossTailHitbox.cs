using System.Collections.Generic;
using UnityEngine;

// GameObject invisivel na cauda. Fica desligado e so e armado pelo BossTailSwipe durante o golpe.
[RequireComponent(typeof(Collider))]
public class BossTailHitbox : MonoBehaviour
{
    [SerializeField] private LayerMask playerMask;

    private readonly HashSet<Transform> alreadyHit = new();
    private Component attacker;
    private Transform origin;
    private int damage;
    private float knockbackSpeed, knockbackUp;

    private void Awake() => GetComponent<Collider>().isTrigger = true;

    public void Arm(Component source, Transform pushOrigin, int dmg, float pushSpeed, float pushUp)
    {
        attacker = source;
        origin = pushOrigin;
        damage = dmg;
        knockbackSpeed = pushSpeed;
        knockbackUp = pushUp;

        alreadyHit.Clear();
        gameObject.SetActive(true);
    }

    public void Disarm() => gameObject.SetActive(false);

    private void OnTriggerEnter(Collider other)
    {
        if ((playerMask.value & (1 << other.gameObject.layer)) == 0) return;

        Transform root = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform;
        if (alreadyHit.Contains(root)) return;

        var damageable = other.GetComponentInParent<IDamageable>();
        if (damageable == null) return;
        alreadyHit.Add(root);   // so depois de achar o IDamageable: outro collider do jogador ainda pode acertar

        var health = other.GetComponentInParent<Health>();
        int before = health != null ? health.Current : 0;

        damageable.ReceberDano(damage, attacker);

        // Golpe bloqueado/aparado nao tira vida: nesse caso o jogador tambem nao e empurrado.
        if (health != null && health.Current == before) return;

        var pushable = other.GetComponentInParent<IKnockbackable>();
        if (pushable == null) return;

        Vector3 away = root.position - origin.position;
        away.y = 0f;
        away = away.sqrMagnitude > 0.001f ? away.normalized : origin.forward;

        pushable.ApplyKnockback(away * knockbackSpeed + Vector3.up * knockbackUp);
    }
}
