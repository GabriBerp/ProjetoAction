using UnityEngine;

// Triggers: Jumped, Attack1, Attack2, Attack3, Died. Bool: Stunned.
// Os triggers dos ataques vem do proprio BossAttack (evento Started), entao nao ha mapa de nomes aqui.
public class BossAnimationDriver : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private BossJump jump;
    [SerializeField] private Health health;

    private static readonly int Jumped  = Animator.StringToHash("Jumped");
    private static readonly int Died    = Animator.StringToHash("Died");
    private static readonly int Stunned = Animator.StringToHash("Stunned");

    private BossAttack[] attacks;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (jump == null) jump = GetComponent<BossJump>();
        if (health == null) health = GetComponent<Health>();
        attacks = GetComponents<BossAttack>();
    }

    private void OnEnable()
    {
        foreach (var a in attacks) a.Started += OnAttackStarted;
        if (jump != null) jump.Jumped += OnJumped;
        health.StunChanged += OnStunChanged;
        health.Died += OnDied;
    }

    private void OnDisable()
    {
        foreach (var a in attacks) a.Started -= OnAttackStarted;
        if (jump != null) jump.Jumped -= OnJumped;
        health.StunChanged -= OnStunChanged;
        health.Died -= OnDied;
    }

    private void OnAttackStarted(int triggerHash) => animator.SetTrigger(triggerHash);
    private void OnJumped() => animator.SetTrigger(Jumped);
    private void OnStunChanged(bool stunned) => animator.SetBool(Stunned, stunned);

    private void OnDied()
    {
        // Health.Die zera o stun sem emitir StunChanged: sem isso o bool ficaria preso em true.
        SetCinematicStun(false);
        if (!CutsceneTriggers.WillStageBossDeath(health)) PlayDefeat();
    }

    internal void SetCinematicStun(bool value) => animator.SetBool(Stunned, value);

    internal void PlayDefeat()
    {
        SetCinematicStun(false);
        animator.SetTrigger(Died);
    }
}
