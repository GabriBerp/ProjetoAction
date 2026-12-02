using UnityEngine;

// Escolhe e mantem o alvo do chefao: acorda quando o jogador entra no aggroRadius e segue nele ate
// ele morrer. Sem cone de visao nem linha de tiro: o chefao sempre sabe onde o jogador esta.
public class BossTargeting : MonoBehaviour
{
    [SerializeField] private LayerMask playerMask;
    [Tooltip("O chefao acorda quando o jogador entra nesse raio.")]
    [SerializeField] private float aggroRadius = 30f;

    private const float ScanInterval = 0.25f;

    private readonly Collider[] buffer = new Collider[8];
    private Health targetHealth;
    private float scanTimer;

    public Transform Target { get; private set; }
    public bool TargetAlive => Target != null && !(targetHealth != null && targetHealth.IsDead);

    // Chamar a cada frame em que o chefao precisa de alvo. A varredura so roda a cada ScanInterval.
    public bool Refresh()
    {
        if (TargetAlive) return true;

        Target = null;
        targetHealth = null;

        scanTimer -= Time.deltaTime;
        if (scanTimer > 0f) return false;

        scanTimer = ScanInterval;
        return Acquire();
    }

    private bool Acquire()
    {
        if (DialogueDirector.PlayerBusy) return false;

        int n = Physics.OverlapSphereNonAlloc(transform.position, aggroRadius, buffer, playerMask,
                                              QueryTriggerInteraction.Ignore);

        for (int i = 0; i < n; i++)
        {
            Collider c = buffer[i];
            Transform root = c.attachedRigidbody != null ? c.attachedRigidbody.transform : c.transform;
            root.TryGetComponent(out Health h);
            if (h != null && h.IsDead) continue;

            Target = root;
            targetHealth = h;
            return true;
        }

        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, aggroRadius);
    }
}
