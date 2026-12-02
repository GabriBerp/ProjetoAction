using System;
using System.Collections;
using UnityEngine;

// Base dos ataques do chefao. Comeca em Begin(), termina quando o clip manda AE_AttackEnd
// (ou quando o watchdog estoura) e avisa o BossNavmesh por Finished.
// Os ataques ficam no GameObject raiz do chefao (junto do Health): o Perfect Parry do jogador
// usa o "attacker" passado no dano para parar quem atacou.
public abstract class BossAttack : MonoBehaviour
{
    [SerializeField] protected BossAnimationEvents animEvents;
    [Tooltip("Encerra o ataque se o AE_AttackEnd nunca chegar, pra o chefao nao travar.")]
    [SerializeField] private float maxDuration = 4f;

    protected Transform target;
    protected bool phase2;

    private int triggerHash;
    private Coroutine watchdog;

    protected abstract string TriggerName { get; }

    // true = o chefao continua girando na direcao do jogador enquanto o ataque roda.
    public virtual bool TracksTarget => false;

    public bool IsRunning { get; private set; }

    public event Action<int> Started;   // hash do trigger do Animator
    public event Action Finished;

    protected virtual void Awake()
    {
        triggerHash = Animator.StringToHash(TriggerName);
        if (animEvents == null) animEvents = GetComponentInChildren<BossAnimationEvents>();
    }

    protected virtual void OnEnable()
    {
        if (animEvents != null) animEvents.AttackEnd += Finish;
    }

    protected virtual void OnDisable()
    {
        if (animEvents != null) animEvents.AttackEnd -= Finish;
        End();
    }

    public void Begin(Transform newTarget, bool isPhase2)
    {
        if (IsRunning) return;

        target = newTarget;
        phase2 = isPhase2;
        IsRunning = true;

        OnBegin();
        watchdog = StartCoroutine(Watchdog());
        Started?.Invoke(triggerHash);
    }

    // Stun ou morte: limpa tudo sem avisar Finished (quem cancelou ja sabe).
    public void Cancel() => End();

    protected void Finish()
    {
        if (!IsRunning) return;
        End();
        Finished?.Invoke();
    }

    protected virtual void OnBegin() { }
    protected virtual void OnEnd() { }

    private void End()
    {
        if (!IsRunning) return;

        IsRunning = false;
        if (watchdog != null) { StopCoroutine(watchdog); watchdog = null; }
        OnEnd();
    }

    private IEnumerator Watchdog()
    {
        yield return new WaitForSeconds(maxDuration);
        watchdog = null;   // evita End() parar a propria corrotina no meio do Finish
        Finish();
    }
}
