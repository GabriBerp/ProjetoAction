using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Unico meio de locomocao do chefao: pulo em arco ate o ponto do NavMesh mais proximo do jogador.
// Se o jogador ainda estiver ali quando o chefao cai, leva a pisada.
public class BossJump : MonoBehaviour
{
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private LayerMask playerMask;

    [Header("Pulo")]
    [SerializeField] private float maxDistance = 10f;
    [SerializeField] private float arcHeight = 3f;
    [Tooltip("Tempo de voo = minFlightTime + distancia * flightTimePerMeter. E a janela pra o jogador desviar.")]
    [SerializeField] private float minFlightTime = 0.55f;
    [SerializeField] private float flightTimePerMeter = 0.05f;

    [Header("Pisada")]
    [SerializeField] private int stompDamage = 45;
    [SerializeField] private float stompRadius = 2.5f;

    private readonly Collider[] buffer = new Collider[8];
    private readonly HashSet<Transform> hitRoots = new();
    private Rigidbody body;
    private bool cancelled;

    public bool IsJumping { get; private set; }

    public event Action Jumped;   // decolou (o driver dispara o trigger "Jumped")
    public event Action Landed;

    private void Awake()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        body = GetComponent<Rigidbody>();
    }

    public bool TryJump(Vector3 worldTarget)
    {
        if (IsJumping || agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh) return false;

        Vector3 flat = worldTarget - transform.position;
        flat.y = 0f;
        if (flat.magnitude > maxDistance)
            worldTarget = transform.position + flat.normalized * maxDistance;

        if (!NavMesh.SamplePosition(worldTarget, out var landing, 3f, NavMesh.AllAreas)) return false;

        cancelled = false;
        StartCoroutine(JumpRoutine(landing.position));
        Jumped?.Invoke();
        return true;
    }

    // Stun/morte no ar: o arco termina (parar no meio deixaria o chefao pendurado), mas sem pisada.
    public void Cancel() => cancelled = true;

    private IEnumerator JumpRoutine(Vector3 landing)
    {
        IsJumping = true;

        agent.isStopped = true;
        agent.updatePosition = false;
        agent.updateRotation = false;

        bool wasKinematic = body != null && body.isKinematic;
        if (body != null) body.isKinematic = true;   // a fisica nao briga com o arco

        Vector3 start = transform.position;
        Vector3 flat = landing - start;
        flat.y = 0f;
        float distance = flat.magnitude;
        Vector3 dir = distance > 0.01f ? flat / distance : transform.forward;
        float flight = minFlightTime + distance * flightTimePerMeter;

        for (float t = 0f; t < 1f; t += Time.deltaTime / flight)
        {
            // Horizontal linear + parabola vertical: 4h*t*(1-t) tem pico exato de arcHeight em t = 0.5.
            Vector3 p = Vector3.Lerp(start, landing, t);
            p.y += 4f * arcHeight * t * (1f - t);
            transform.position = p;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir),
                                                  12f * Time.deltaTime);
            yield return null;
        }

        transform.position = landing;

        // A morte desliga o agente no meio do arco: so mexe nele se ainda estiver ativo.
        if (agent != null && agent.isActiveAndEnabled)
        {
            agent.updatePosition = true;
            agent.updateRotation = true;
            if (agent.isOnNavMesh) agent.Warp(landing);
        }

        if (body != null) body.isKinematic = wasKinematic;

        IsJumping = false;
        if (!cancelled) Stomp(landing);
        Landed?.Invoke();
    }

    private void Stomp(Vector3 center)
    {
        hitRoots.Clear();
        int n = Physics.OverlapSphereNonAlloc(center, stompRadius, buffer, playerMask,
                                              QueryTriggerInteraction.Ignore);

        for (int i = 0; i < n; i++)
        {
            Collider c = buffer[i];
            Transform root = c.attachedRigidbody != null ? c.attachedRigidbody.transform : c.transform;
            if (!hitRoots.Add(root)) continue;

            // Sem "attacker": pisada nao e bloqueavel nem aparavel.
            var damageable = c.GetComponentInParent<IDamageable>();
            if (damageable != null) damageable.ReceberDano(stompDamage);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.7f);
        Gizmos.DrawWireSphere(transform.position, stompRadius);
        Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, maxDistance);
    }
}
