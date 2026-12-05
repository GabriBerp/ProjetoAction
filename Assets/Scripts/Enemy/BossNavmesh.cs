using UnityEngine;
using UnityEngine.AI;

// Chefao: so se move pulando. Toda acao (pulo ou ataque) e seguida de um Idle antes da proxima decisao.
// Sem tamanhos, sem pegar item, sem visao em cone: acorda quando o jogador entra no aggroRadius.
[RequireComponent(typeof(NavMeshAgent))]
public class BossNavmesh : MonoBehaviour, ILockable
{
    public enum BossState { Dormant, Idle, Jumping, Attacking, Dead }

    [Header("Referencias")]
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private Health health;
    [SerializeField] private BossTargeting targeting;
    [SerializeField] private BossJump jump;
    [SerializeField] private BossTailSwipe tailSwipe;      // Ataque 1
    [SerializeField] private BossCallAllies callAllies;    // Ataque 2
    [SerializeField] private BossMissileAttack missile;    // Ataque 3

    [Header("Vida do chefão")]
    [Tooltip("Vida base do chefão. Ajustada em código no Start para cobrir o valor do Inspector.")]
    [SerializeField] private int bossBaseHealth = 280;

    [SerializeField] private float turnSpeed = 240f;

    [Header("Alcance")]
    [Tooltip("Ate aqui: Ataque 1.")]
    [SerializeField] private float shortRange = 4.5f;
    [Tooltip("Daqui pra frente: Ataque 3. Entre os dois: pulo.")]
    [SerializeField] private float longRange = 12f;

    [Header("Ritmo")]
    [SerializeField] private float idleTime = 1f;
    [SerializeField] private float phase2IdleTime = 0.4f;
    [SerializeField] private float extraWaitTime = 1f;

    [Header("Decisao (ordem: esperar, chamar aliados, alcance)")]
    [SerializeField, Range(0f, 1f)] private float extraWaitChance = 0.08f;
    [SerializeField, Range(0f, 1f)] private float callAlliesChance = 0.5f;
    [Tooltip("Chance de pular em vez de atacar quando o jogador esta em alcance curto ou longo.")]
    [SerializeField, Range(0f, 1f)] private float jumpChance = 0.25f;

    [Header("Fase 2")]
    [SerializeField, Range(0f, 1f)] private float phase2HealthFraction = 0.4f;
    [Tooltip("Chance de repetir o Ataque 3 assim que ele termina, sem Idle.")]
    [SerializeField, Range(0f, 1f)] private float missileChainChance = 0.35f;
    [Tooltip("Maximo de repeticoes seguidas (alem do disparo original).")]
    [SerializeField] private int missileChainMax = 7;

    private BossAttack[] attacks;
    private BossAttack current;
    private BossState state = BossState.Dormant;
    private bool locked;
    private bool phase2;

    private float idleTimer;
    private int chainCount;

    private Transform Target => targeting.Target;

    public BossState State => state;
    public bool Phase2 => phase2;
    public event System.Action PhaseTwoStarted;

    public bool Locked
    {
        get => locked;
        set
        {
            if (locked == value) return;
            locked = value;
            if (!value || state == BossState.Dead) return;

            // Stun cancela o ataque no meio: hitbox ligado ou missil pendente nao podem sobreviver a ele.
            if (state == BossState.Attacking)
            {
                if (current != null) current.Cancel();
                EnterIdle();
            }
            else if (state == BossState.Jumping) jump.Cancel();
        }
    }

    private void Awake()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (health == null) health = GetComponent<Health>();
        if (targeting == null) targeting = GetComponent<BossTargeting>();
        if (jump == null) jump = GetComponent<BossJump>();
        if (tailSwipe == null) tailSwipe = GetComponent<BossTailSwipe>();
        if (callAllies == null) callAllies = GetComponent<BossCallAllies>();
        if (missile == null) missile = GetComponent<BossMissileAttack>();

        attacks = new BossAttack[] { tailSwipe, callAllies, missile };

        // Impõe a vida do chefão com valor de código (override do Inspector).
        if (health != null && bossBaseHealth > 0)
            health.SetMaxHealth(bossBaseHealth);
    }

    private void OnEnable()
    {
        if (health != null)
        {
            health.Died += HandleDeath;
            health.Damaged += OnDamaged;
        }

        if (jump != null) jump.Landed += OnLanded;
        foreach (var a in attacks) if (a != null) a.Finished += OnAttackFinished;
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.Died -= HandleDeath;
            health.Damaged -= OnDamaged;
        }

        if (jump != null) jump.Landed -= OnLanded;
        foreach (var a in attacks) if (a != null) a.Finished -= OnAttackFinished;
    }

    private void Update()
    {
        if (state == BossState.Dead || locked) return;

        switch (state)
        {
            case BossState.Dormant:
                if (targeting.Refresh()) EnterIdle();
                break;

            case BossState.Idle:
                TickIdle();
                break;

            case BossState.Attacking:
                if (current != null && current.TracksTarget && Target != null) Face(Target.position);
                break;
        }
    }

    // ---------- DECISAO ----------
    private void EnterIdle()
    {
        state = BossState.Idle;
        current = null;
        idleTimer = phase2 ? phase2IdleTime : idleTime;
    }

    private void TickIdle()
    {
        if (!targeting.Refresh() || DialogueDirector.PlayerBusy) return;   // dialogo: o chefao ignora o jogador

        Face(Target.position);

        idleTimer -= Time.deltaTime;
        if (idleTimer <= 0f) Decide();
    }

    private void Decide()
    {
        if (Random.value < extraWaitChance)
        {
            idleTimer = extraWaitTime;
            return;
        }

        if (callAllies != null && callAllies.CanSummon && Random.value < callAlliesChance)
        {
            StartAttack(callAllies);
            return;
        }

        float dist = FlatDistance(transform.position, Target.position);

        // Faixa media: nem a cauda alcanca nem vale um missil, entao ele se aproxima pulando.
        if (dist > shortRange && dist < longRange)
        {
            StartJump();
            return;
        }

        if (Random.value < jumpChance) StartJump();
        else StartAttack(dist <= shortRange ? tailSwipe : missile);
    }

    private void StartJump()
    {
        if (jump == null || !jump.TryJump(Target.position))
        {
            EnterIdle();   // sem NavMesh por perto: espera e decide de novo
            return;
        }

        state = BossState.Jumping;
        FeedbackBus.Raise(FeedbackCue.BossJump, transform.position);
    }

    private void StartAttack(BossAttack attack)
    {
        if (attack == null)
        {
            EnterIdle();
            return;
        }

        chainCount = 0;
        current = attack;
        state = BossState.Attacking;
        if (attack == tailSwipe) FeedbackBus.Raise(FeedbackCue.BossTail, transform.position);
        if (attack == missile) FeedbackBus.Raise(FeedbackCue.BossMissile, transform.position);
        attack.Begin(Target, phase2);
    }

    private void OnAttackFinished()
    {
        if (state != BossState.Attacking) return;

        // Fase 2: o Ataque 3 pode se repetir na hora, sem passar pelo Idle.
        bool chain = current == missile && phase2 && chainCount < missileChainMax
                     && targeting.TargetAlive
                     && Random.value < missileChainChance;

        if (chain)
        {
            chainCount++;
            FeedbackBus.Raise(FeedbackCue.BossMissile, transform.position);
            missile.Begin(Target, phase2);
            return;
        }

        EnterIdle();
    }

    private void OnLanded()
    {
        if (state == BossState.Jumping) EnterIdle();
    }

    // ---------- FASE 2 ----------
    private void OnDamaged(int amount)
    {
        if (phase2 || health.Current <= 0) return;
        if ((float)health.Current / health.Max > phase2HealthFraction) return;

        phase2 = true;
        FeedbackBus.Raise(FeedbackCue.BossPhaseTwo, transform.position);
        if (state == BossState.Idle) idleTimer = Mathf.Min(idleTimer, phase2IdleTime);
        PhaseTwoStarted?.Invoke();
    }

    // ---------- MORTE ----------
    private void HandleDeath()
    {
        state = BossState.Dead;

        foreach (var a in attacks) if (a != null) a.Cancel();
        if (jump != null) jump.Cancel();

        if (agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = true;
        }
        agent.enabled = false;
    }

    // ---------- util ----------
    private void Face(Vector3 p)
    {
        Vector3 d = p - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d),
                                                      turnSpeed * Time.deltaTime);
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, shortRange);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, longRange);
    }
}
