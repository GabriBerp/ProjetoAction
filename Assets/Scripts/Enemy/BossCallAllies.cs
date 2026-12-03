using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Ataque 2: invoca aliados em anel ao redor do chefao no frame do clip que chama AE_SpawnAllies.
public class BossCallAllies : BossAttack
{
    [SerializeField] private EnemyNavmesh[] allyPrefabs;
    [Tooltip("Tamanhos sorteados para cada aliado. Vazio = Normal.")]
    [SerializeField] private RatSize[] allowedSizes;
    [SerializeField] private int allyCount = 3;
    [SerializeField] private int allyCountPhase2 = 6;
    [Tooltip("O chefao so escolhe este ataque se houver menos aliados vivos que isso.")]
    [SerializeField] private int maxAliveAllies = 8;
    [SerializeField] private float spawnRadius = 3.5f;
    [Tooltip("Raio do barulho emitido na posicao do jogador apos o chamado, pra os aliados irem la. " +
             "Tambem alerta outros ratos dentro do raio. 0 = sem alerta.")]
    [SerializeField] private float alertRadius = 30f;

    // Se o primeiro ponto nao cai no NavMesh, tenta mais perto do chefao.
    private static readonly float[] radiusSteps = { 1f, 0.75f, 0.5f };

    private readonly List<Health> alive = new();
    private bool spawned;

    protected override string TriggerName => "Attack2";

    public bool CanSummon
    {
        get
        {
            alive.RemoveAll(h => h == null || h.IsDead);
            return alive.Count < maxAliveAllies;
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (animEvents != null) animEvents.SpawnAllies += SpawnWave;
    }

    protected override void OnDisable()
    {
        if (animEvents != null) animEvents.SpawnAllies -= SpawnWave;
        base.OnDisable();
    }

    protected override void OnBegin() => spawned = false;

    private void SpawnWave()
    {
        if (!IsRunning || spawned || allyPrefabs == null || allyPrefabs.Length == 0) return;
        spawned = true;

        int count = phase2 ? allyCountPhase2 : allyCount;
        float startAngle = Random.value * 360f;

        for (int i = 0; i < count; i++)
        {
            if (TryFindSpawnPoint(startAngle + 360f / count * i, out Vector3 point))
                Spawn(point);
        }

        if (alertRadius > 0f && target != null)
            StartCoroutine(AlertAfterSetup(target.position));
    }

    private bool TryFindSpawnPoint(float angle, out Vector3 point)
    {
        Vector3 dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;

        foreach (float k in radiusSteps)
        {
            Vector3 wanted = transform.position + dir * spawnRadius * k;
            if (!NavMesh.SamplePosition(wanted, out var hit, 2f, NavMesh.AllAreas)) continue;

            point = hit.position;
            return true;
        }

        point = default;
        return false;
    }

    private void Spawn(Vector3 point)
    {
        EnemyNavmesh prefab = allyPrefabs[Random.Range(0, allyPrefabs.Length)];
        if (prefab == null) return;

        Vector3 look = (target != null ? target.position : transform.position + transform.forward) - point;
        look.y = 0f;
        Quaternion rot = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity;

        EnemyNavmesh ally = Instantiate(prefab, point, rot);

        RatSize size = allowedSizes != null && allowedSizes.Length > 0
            ? allowedSizes[Random.Range(0, allowedSizes.Length)]
            : RatSize.Normal;
        ally.Setup(size);

        if (ally.TryGetComponent(out Health h)) alive.Add(h);
    }

    // O Start do EnemyNavmesh chama Setup() de novo e volta o rato pra Patrol. O barulho precisa
    // chegar depois disso, senao o alerta e apagado antes de ele comecar a andar.
    private IEnumerator AlertAfterSetup(Vector3 playerPosition)
    {
        yield return null;
        yield return null;
        Noise.Emit(playerPosition, alertRadius);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.8f, 0.2f, 1f, 0.7f);
        Gizmos.DrawWireSphere(transform.position, spawnRadius);
    }
}
