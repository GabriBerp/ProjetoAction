using UnityEngine;

// Ataque 1: balanco de cauda. O clip liga e desliga o hitbox por Animation Event.
public class BossTailSwipe : BossAttack
{
    [SerializeField] private BossTailHitbox hitbox;
    [SerializeField] private int damage = 25;
    [SerializeField] private float phase2DamageMultiplier = 1.5f;
    [Tooltip("Velocidade horizontal do empurrao. Distancia aproximada = velocidade / knockbackDamping do jogador.")]
    [SerializeField] private float knockbackSpeed = 14f;
    [SerializeField] private float knockbackUp = 4f;

    protected override string TriggerName => "Attack1";

    protected override void Awake()
    {
        base.Awake();
        if (hitbox != null) hitbox.Disarm();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (animEvents == null) return;
        animEvents.TailHitOn += HitOn;
        animEvents.TailHitOff += HitOff;
    }

    protected override void OnDisable()
    {
        if (animEvents != null)
        {
            animEvents.TailHitOn -= HitOn;
            animEvents.TailHitOff -= HitOff;
        }
        base.OnDisable();
    }

    private void HitOn()
    {
        if (!IsRunning || hitbox == null) return;

        int dmg = Mathf.RoundToInt(damage * (phase2 ? phase2DamageMultiplier : 1f));
        hitbox.Arm(this, transform, dmg, knockbackSpeed, knockbackUp);
    }

    private void HitOff()
    {
        if (hitbox != null) hitbox.Disarm();
    }

    // Stun/morte no meio do golpe nao pode deixar o hitbox ligado.
    protected override void OnEnd()
    {
        if (hitbox != null) hitbox.Disarm();
    }
}
