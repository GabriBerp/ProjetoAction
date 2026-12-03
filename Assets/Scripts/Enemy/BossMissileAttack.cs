using UnityEngine;

// Ataque 3: o projetil nasce no frame do clip que chama AE_FireMissile e segue reto na direcao
// em que o jogador estava NAQUELE frame (a direcao nao e atualizada depois).
public class BossMissileAttack : BossAttack
{
    [SerializeField] private BossMissile missilePrefab;
    [Tooltip("Ponto de saida do missil. Vazio = acima da raiz do chefao.")]
    [SerializeField] private Transform muzzle;
    [Tooltip("Quem leva dano da explosao (jogador, e o que mais voce quiser que quebre).")]
    [SerializeField] private LayerMask damageMask;
    [SerializeField] private int damage = 35;
    [SerializeField] private float phase2DamageMultiplier = 1.7f;
    [SerializeField] private float missileSpeed = 16f;
    [SerializeField] private float blastRadius = 3.5f;
    [Tooltip("Altura da mira acima dos pes do alvo.")]
    [SerializeField] private float aimHeight = 0.7f;

    private bool fired;

    protected override string TriggerName => "Attack3";

    // Gira junto com o jogador pra o disparo sair de frente, nao de lado.
    public override bool TracksTarget => true;

    protected override void OnEnable()
    {
        base.OnEnable();
        if (animEvents != null) animEvents.FireMissile += Fire;
    }

    protected override void OnDisable()
    {
        if (animEvents != null) animEvents.FireMissile -= Fire;
        base.OnDisable();
    }

    protected override void OnBegin() => fired = false;

    private void Fire()
    {
        if (!IsRunning || fired || target == null || missilePrefab == null) return;
        fired = true;   // um clip com o evento duplicado nao dispara dois misseis

        Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up;
        Vector3 dir = target.position + Vector3.up * aimHeight - origin;
        dir = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;

        int dmg = Mathf.RoundToInt(damage * (phase2 ? phase2DamageMultiplier : 1f));

        BossMissile missile = Instantiate(missilePrefab, origin, Quaternion.LookRotation(dir));
        missile.Launch(dir, missileSpeed, dmg, blastRadius, damageMask, this, transform);
    }
}
