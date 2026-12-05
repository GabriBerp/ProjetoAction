using System.Collections.Generic;
using UnityEngine;

// Missil reto: voa na direcao fixada no disparo e explode ao tocar em qualquer coisa solida
// (ou ao fim do tempo de vida), causando dano em area.
[RequireComponent(typeof(Rigidbody))]
public class BossMissile : MonoBehaviour
{
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private float lifetime = 6f;

    private readonly Collider[] buffer = new Collider[16];
    private readonly HashSet<Transform> hitRoots = new();

    private LayerMask damageMask;
    private Component attacker;
    private int damage;
    private float radius;
    private bool exploded;

    public void Launch(Vector3 direction, float speed, int dmg, float blastRadius,
                       LayerMask mask, Component source, Transform owner)
    {
        damage = dmg;
        radius = blastRadius;
        damageMask = mask;
        attacker = source;

        var rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        // Projetil rapido: sem isso atravessa paredes finas entre dois ticks de fisica.
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.linearVelocity = direction * speed;

        // Ele nasce encostado no chefao: ignora so os colliders dele, senao explodia no proprio dono.
        var mine = GetComponentsInChildren<Collider>();
        foreach (var ownerCol in owner.GetComponentsInChildren<Collider>())
            foreach (var m in mine)
                Physics.IgnoreCollision(ownerCol, m);

        Invoke(nameof(Explode), lifetime);
    }

    private void OnCollisionEnter(Collision collision) => Explode();

    private void Explode()
    {
        if (exploded) return;
        exploded = true;
        CancelInvoke();

        FeedbackPopups.Sound("Blast", transform.position);
        HazardVisuals.Burst(transform.position, radius);
        hitRoots.Clear();
        int n = Physics.OverlapSphereNonAlloc(transform.position, radius, buffer, damageMask,
                                              QueryTriggerInteraction.Ignore);

        for (int i = 0; i < n; i++)
        {
            Collider c = buffer[i];
            Transform root = c.attachedRigidbody != null ? c.attachedRigidbody.transform : c.transform;
            if (!hitRoots.Add(root)) continue;   // varios colliders do mesmo alvo = um dano so

            var damageable = c.GetComponentInParent<IDamageable>();
            if (damageable != null) damageable.ReceberDano(damage, attacker);
        }

        if (explosionPrefab != null)
            Destroy(Instantiate(explosionPrefab, transform.position, Quaternion.identity), 4f);

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}

