using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class HideoutTraining : MonoBehaviour
{
    public const string SceneName = "TrainingHideout";
    internal static string GameScene { get; set; } = "SampleScene";

    [SerializeField] private CharacterMotor player;
    [SerializeField] private Transform[] stations;
    [SerializeField] private GameObject flashlightPrefab;
    [SerializeField] private Transform flashlightStand;
    [SerializeField] private Pickable practiceWeapon;
    [SerializeField] private Transform weaponStand;
    [SerializeField] private Health dummy;
    [SerializeField] private Transform dummyHammer;

    private enum Lesson { Walk, Jump, TripleJump, Glide, Pickup, Use, Throw, Guard, Fight, Exit, Finished }

    private Lesson lesson;
    private PlayerHand hand;
    private Glider glider;
    private Defense defense;
    private Pickable flashlight;
    private TextMeshPro sign;
    private int jumps;
    private bool walking;
    private Vector3 startPosition;
    private Vector3 hammerRest;
    private float strikeAt;
    private bool windingUp;
    private const float Windup = 1.15f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetDestination() => GameScene = "SampleScene";

    private void Start()
    {
        hand = player.GetComponent<PlayerHand>();
        glider = player.GetComponent<Glider>();
        defense = player.GetComponent<Defense>();
        player.GetComponent<Health>().Invulnerable = true;
        startPosition = player.transform.position;
        hammerRest = dummyHammer.localEulerAngles;
        hand.HeldChanged += OnHeldChanged;
        hand.ItemUsed += OnItemUsed;
        hand.ItemTossed += OnItemTossed;
        player.Jumped += OnJumped;
        player.AirJumped += OnAirJumped;
        player.Landed += OnLanded;
        dummy.Died += OnDummyDefeated;
        dummy.gameObject.SetActive(false);
        practiceWeapon.gameObject.SetActive(false);
        ShowLesson(Lesson.Walk);
    }

    private void OnDestroy()
    {
        if (hand != null)
        {
            hand.HeldChanged -= OnHeldChanged;
            hand.ItemUsed -= OnItemUsed;
            hand.ItemTossed -= OnItemTossed;
        }
        if (player != null)
        {
            player.Jumped -= OnJumped;
            player.AirJumped -= OnAirJumped;
            player.Landed -= OnLanded;
        }
        if (dummy != null) dummy.Died -= OnDummyDefeated;
    }

    private void Update()
    {
        if (lesson == Lesson.Finished) return;

        if (player.transform.position.y < -3f)
        {
            var body = player.GetComponent<Rigidbody>();
            body.position = startPosition;
            body.linearVelocity = Vector3.zero;
        }

        switch (lesson)
        {
            case Lesson.Walk:
                walking |= player.IsMoving;
                if (walking && Near(stations[0], 1.4f)) ShowLesson(Lesson.Jump);
                break;
            case Lesson.Glide:
                int stamina = Mathf.RoundToInt(glider.StaminaNormalized * 100f);
                sign.text = $"PISTA DE PLANAGEM\nSuba os degraus à esquerda, pule e solte Espaço.\nNa descida, segure Espaço para planar.\nStamina da asa  {stamina}%  •  Solte para recarregar.";
                if (Near(stations[2], 5f) && glider.IsGliding && stamina <= 80) ShowLesson(Lesson.Pickup);
                break;
            case Lesson.Pickup:
            case Lesson.Use:
            case Lesson.Throw:
                if (Keyboard.current?.gKey.wasPressedThisFrame == true && hand.Held == null && !flashlight.IsHeld)
                    ReturnToStand(flashlight, flashlightStand);
                break;
            case Lesson.Guard:
            case Lesson.Fight:
                UpdateSparring();
                break;
            case Lesson.Exit:
                if (Near(stations[5], 1.4f)) Finish();
                break;
        }
    }

    private bool Near(Transform point, float distance) =>
        (player.transform.position - point.position).sqrMagnitude <= distance * distance;

    private void ShowLesson(Lesson next)
    {
        lesson = next;
        if (sign != null) Destroy(sign.gameObject);
        int station = next switch
        {
            Lesson.Walk => 0,
            Lesson.Jump or Lesson.TripleJump => 1,
            Lesson.Glide => 2,
            Lesson.Pickup or Lesson.Use or Lesson.Throw => 3,
            Lesson.Guard or Lesson.Fight => 4,
            _ => 5
        };
        string text = next switch
        {
            Lesson.Walk => "POSTO DE TREINO\nUse W A S D e chegue à marca pintada no chão.",
            Lesson.Jump => "SALTOS\nAperte Espaço para pular.",
            Lesson.TripleJump => "TRÊS PULOS\nPule do chão e aperte Espaço mais duas vezes no ar.",
            Lesson.Glide => "PISTA DE PLANAGEM",
            Lesson.Pickup => "BANCADA DE EQUIPAMENTO\nMire na lanterna e aperte E para pegar.\n[G] devolve a lanterna ao suporte.",
            Lesson.Use => "LANTERNA\nClique com o botão esquerdo para acender ou apagar.\nSe guardou na bolsa, aperte F para tirar. [G] repõe.",
            Lesson.Throw => "ÁREA DE TESTE\nAponte à frente e aperte Q para arremessar.\n[F] tira da bolsa. [G] repõe.",
            Lesson.Guard => "RINGUE DE TREINO\nMire no bastão e aperte E para pegar.\nChegue de frente ao boneco e segure o botão direito\nquando ele erguer o martelo. [F] tira da bolsa. [G] repõe.",
            Lesson.Fight => "CONTRA-ATAQUE\nSolte a guarda para recarregar as cargas.\nChegue perto e use o botão esquerdo para acertar o boneco.\nBloqueie no último instante para aparar.",
            _ => "SAÍDA DO TREINO\nChegue à faixa verde para encerrar."
        };
        var anchor = stations[station].Find("Placa");
        sign = DialogueFont.CreateWorldText("Instrução", anchor, text,
            new Color(1f, .90f, .65f), 38f, .14f);
        sign.textWrappingMode = TextWrappingModes.NoWrap;
        sign.transform.localScale = Vector3.one * .038f;
        sign.transform.localPosition = Vector3.up * .14f;

        if (next == Lesson.Pickup)
        {
            flashlight = Instantiate(flashlightPrefab, flashlightStand.position, flashlightStand.rotation)
                .GetComponent<Pickable>();
        }

        if (next == Lesson.Guard)
        {
            Destroy(flashlight.gameObject);
            practiceWeapon.gameObject.SetActive(true);
            dummy.gameObject.SetActive(true);
            dummy.Invulnerable = true;
            strikeAt = Time.time + 2f;
        }
    }

    private void OnJumped()
    {
        if (lesson == Lesson.Jump)
        {
            ShowLesson(Lesson.TripleJump);
            jumps = 1;
        }
        else if (lesson == Lesson.TripleJump) jumps = 1;
    }

    private void OnAirJumped()
    {
        if (lesson == Lesson.TripleJump && jumps > 0 && ++jumps == 3)
            ShowLesson(Lesson.Glide);
    }

    private void OnLanded(float _) => jumps = 0;

    private void OnHeldChanged(IPickable item)
    {
        if (lesson == Lesson.Pickup && ReferenceEquals(item, flashlight)) ShowLesson(Lesson.Use);
    }

    private void OnItemUsed()
    {
        if (lesson == Lesson.Use && ReferenceEquals(hand.Held, flashlight)) ShowLesson(Lesson.Throw);
    }

    private void OnItemTossed()
    {
        if (lesson == Lesson.Throw && !flashlight.IsHeld) ShowLesson(Lesson.Guard);
    }

    private void UpdateSparring()
    {
        if (hand.Held == null && Keyboard.current?.gKey.wasPressedThisFrame == true && !practiceWeapon.IsHeld)
            ReturnToStand(practiceWeapon, weaponStand);

        bool inRange = Near(dummy.transform, 2.15f);
        if (!windingUp)
        {
            if (!inRange || !ReferenceEquals(hand.Held, practiceWeapon) || Time.time < strikeAt) return;
            windingUp = true;
            strikeAt = Time.time + Windup;
            FeedbackPopups.Sound("Swing", dummy.transform.position);
        }

        float progress = Mathf.Clamp01(1f - (strikeAt - Time.time) / Windup);
        dummyHammer.localRotation = Quaternion.Euler(hammerRest + Vector3.right * (72f * progress));
        if (progress < 1f) return;

        windingUp = false;
        strikeAt = Time.time + 1.45f;
        dummyHammer.localRotation = Quaternion.Euler(hammerRest);
        if (!inRange) return;

        DefenseResult result = defense.TryDefend(dummy);
        if (result != DefenseResult.None && lesson == Lesson.Guard)
        {
            dummy.Invulnerable = false;
            ShowLesson(Lesson.Fight);
        }
        else if (result == DefenseResult.None)
            FeedbackPopups.Sound("Impact", player.transform.position);
    }

    private void OnDummyDefeated()
    {
        if (lesson == Lesson.Fight)
        {
            dummy.gameObject.SetActive(false);
            ShowLesson(Lesson.Exit);
        }
    }

    private static void ReturnToStand(Pickable item, Transform stand)
    {
        var body = item.GetComponent<Rigidbody>();
        body.position = stand.position;
        body.rotation = stand.rotation;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }

    private void Finish()
    {
        lesson = Lesson.Finished;
        player.Locked = true;
        player.GetComponent<PlayerLook>().enabled = false;
        hand.enabled = false;
        defense.StopBlock();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        TrainingChoice.Show(transform, "Treino concluído", "Quer praticar de novo antes de sair?",
            "Refazer o tutorial", "Seguir para o jogo", repeat => StartCoroutine(Leave(repeat)));
    }

    private IEnumerator Leave(bool repeat)
    {
        yield return ScreenFader.Instance.FadeTo(1f, .55f);
        SceneManager.LoadScene(repeat ? SceneName : GameScene);
    }
}

