using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CharacterMotor : MonoBehaviour
{
    [SerializeField] private float baseSpeed = 5f;
    [SerializeField] private float runMultiplier = 1.5f;
    [SerializeField] private float jumpForce = 6f;

    private Rigidbody rb;
    private IMoveInput input;
    private int onGround = 0;
    private float lastFallSpeed;   // velocidade vertical (descendo) do Ãºltimo FixedUpdate
    private Vector3 localDir;
    private bool jumpRequested;

    public bool IsGrounded => onGround > 0;

    // ParÃ¢metro: velocidade da queda no momento do impacto (valor positivo)
    public event Action<float> Landed;
    private float speed;
    public event Action Jumped;
    public bool IsMoving => localDir.sqrMagnitude > 0.01f;
    public bool Locked { get; set; }   // true = stun/morte (nÃ£o move nem pula)
    private PlayerLook look;
    [SerializeField] private float airJumpForce = 5.5f;
    [SerializeField] private int maxAirJumps = 1;
    [SerializeField] private float coyoteTime = 0.12f;

    private float coyoteTimer;
    private int airJumpsLeft;
    private float stepTimer;

    public event Action AirJumped;
    public float MaxFallSpeed { get; set; } = float.PositiveInfinity;

    [Header("Som dos passos (para a IA ouvir)")]
    [Tooltip("Raio do barulho correndo. 0 = correndo sem fazer barulho.")]
    [SerializeField] private float runNoiseRadius = 14f;
    [Tooltip("Intervalo entre passos audiveis, em segundos.")]
    [SerializeField] private float runStepInterval = 0.45f;

    [Header("Water")]
    [SerializeField] private float waterSpeedMultiplier = 0.6f;  // velocidade com 100% submerso
    [SerializeField] private float waterGravityCancel = 0.85f;   // 0 = sem efeito, 1 = gravidade zerada
    [SerializeField] private float waterVerticalDrag = 4f;       // quanto mais, mais "lento" sobe/desce
    [SerializeField] private float swimForce = 4f;               // impulso de cada "braÃ§ada"
    [SerializeField] private float swimThreshold = 0.5f;        // submersÃ£o mÃ­nima pra poder nadar

    public float Submersion { get; set; }
    private bool CanSwim => Submersion >= swimThreshold;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        input = GetComponent<IMoveInput>();
        look = GetComponent<PlayerLook>();
    }

    private void Update()
    {
        input ??= GetComponent<IMoveInput>();
        if (input == null) return;

        if (Locked)
        {
            localDir = Vector3.zero;
            input.ConsumeJump();
            jumpRequested = false;
        }
        else
        {
            localDir = Vector3.ClampMagnitude(input.MoveDirection, 1f);
            // acumula: se o FixedUpdate ainda nÃ£o rodou, o pedido nÃ£o se perde
            if (input.ConsumeJump()) jumpRequested = true;
        }

        float waterMul = Mathf.Lerp(1f, waterSpeedMultiplier, Submersion);
        speed = (input.Run ? baseSpeed * runMultiplier : baseSpeed) * waterMul * (GetComponent<Health>()?.SpeedMultiplier ?? 1f);

        EmitFootsteps();
    }

    // Correr faz barulho: e assim que um rato que nao esta vendo o jogador sabe que ele passou.
    private void EmitFootsteps()
    {
        bool running = !Locked && IsGrounded && localDir.sqrMagnitude > 0.01f;

        if (!running)
        {
            stepTimer = 0f;   // o primeiro passo sai assim que ele voltar a correr
            return;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f) return;

        stepTimer = runStepInterval * (input.Run ? 0.48f : 0.88f);
        FeedbackPopups.Sound("Step", transform.position);
        if (input.Run) Noise.Emit(transform.position, runNoiseRadius);
    }

    void FixedUpdate()
    {
        float yVel = rb.linearVelocity.y;

        if (!IsGrounded)
            lastFallSpeed = Mathf.Max(0f, -yVel);
        else if (yVel < 0f)
            yVel = 0f;

        // yVel <= 0.01 evita recarregar pulos nos ticks logo apÃ³s o pulo, quando
        // o OnCollisionExit ainda nÃ£o chegou e IsGrounded continua true.
        if (IsGrounded && yVel <= 0.01f)
        {
            coyoteTimer = coyoteTime;
            airJumpsLeft = maxAirJumps;
        }
        else
        {
            coyoteTimer = Mathf.Max(0f, coyoteTimer - Time.fixedDeltaTime);
        }

        if (Submersion > 0f)
        {
            float dt = Time.fixedDeltaTime;
            // cancela parte da gravidade (flutuaÃ§Ã£o) e amortece a velocidade vertical
            yVel += -Physics.gravity.y * waterGravityCancel * Submersion * dt;
            yVel = Mathf.Lerp(yVel, 0f, waterVerticalDrag * Submersion * dt);
        }

        if (jumpRequested)
        {
            jumpRequested = false;
            if (!Locked)
            {
                if (CanSwim)
                {
                    yVel = swimForce;                 // cada aperto = uma braÃ§ada
                    coyoteTimer = 0f;
                    airJumpsLeft = maxAirJumps;       // sair da Ã¡gua nÃ£o gasta o pulo duplo
                    Jumped?.Invoke();                 // remova se isso toca som/animaÃ§Ã£o de pulo
                }
                else if (coyoteTimer > 0f)
                {
                    yVel = jumpForce;
                    FeedbackPopups.Sound("Jump", transform.position);
                    coyoteTimer = 0f;   // impede um segundo pulo "de chÃ£o" durante a subida
                    Jumped?.Invoke();
                }
                else if (airJumpsLeft > 0)
                {
                    yVel = airJumpForce;
                    FeedbackPopups.Sound("Jump", transform.position);
                    airJumpsLeft--;
                    AirJumped?.Invoke();
                }
            }
        }

        yVel = Mathf.Max(yVel, -MaxFallSpeed);

        Quaternion facing = look != null
            ? Quaternion.Euler(0f, look.Yaw, 0f)
            : transform.rotation;

        Vector3 worldDir = facing * localDir;
        rb.linearVelocity = new Vector3(worldDir.x * speed, yVel, worldDir.z * speed);
    }

    void OnCollisionEnter(Collision c)
    {
        if (!c.gameObject.CompareTag("Ground")) return;

        // SÃ³ dispara se estava no ar (onGround == 0 antes de incrementar)
        if (onGround == 0 && lastFallSpeed > 0f)
        {
            if (lastFallSpeed > 1f) FeedbackPopups.Sound("Land", transform.position);
            Landed?.Invoke(lastFallSpeed);
            lastFallSpeed = 0f;
        }
        onGround++;
    }

    void OnCollisionExit(Collision c)
    {
        if (c.gameObject.CompareTag("Ground")) onGround--;
    }
}
