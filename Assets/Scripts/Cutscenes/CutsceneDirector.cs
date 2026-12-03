using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum CutsceneActorKind
{
    Center,
    Player,
    Rat1,
    Rat2,
    Rat3,
    Leader,
    Miau1,
    Miau2,
    Miau3,
    Gatt
}

// ---------- Passos do roteiro ----------

public abstract class CutsceneStep { }

// Um plano: a câmera do Cinemachine fica parada no offset (em alturas do foco) e
// deriva até offset+drift durante a duração. Trocar de plano = blend do CinemachineBrain.
public sealed class Shot : CutsceneStep
{
    public CutsceneActorKind focus = CutsceneActorKind.Center;
    public Vector3 offset = new Vector3(0f, 1.7f, -3.6f);
    public Vector3 drift;
    public Vector3 lookOffset;
    public float duration = 4f;
    public float fov = 52f;
}

public sealed class Say : CutsceneStep
{
    public CutsceneActorKind speaker = CutsceneActorKind.Center;
    public string label = "";
    public string text = "";
    public float hold = 0.9f;
}

public sealed class Wait : CutsceneStep { public float seconds = 0.6f; }

public sealed class Fade : CutsceneStep
{
    public bool toBlack = true;
    public float seconds = 0.8f;
}

public enum CastSpawnKind { Rats, RatsAndLeader, Leader, Bystanders }

public sealed class CastSpawn : CutsceneStep { public CastSpawnKind kind = CastSpawnKind.Rats; }

public sealed class CastClear : CutsceneStep { }

public enum ActorAction { FacePlayer, Hop, Still, Flee, StepAside }

public sealed class Act : CutsceneStep
{
    public CutsceneActorKind who;
    public ActorAction action = ActorAction.FacePlayer;
}

public enum BossAction { Lock, Unlock, FacePlayer }

public sealed class BossAct : CutsceneStep { public BossAction action = BossAction.Lock; }

public enum MoveTarget { FridgeExit, Table }

public sealed class Move : CutsceneStep { public MoveTarget target = MoveTarget.Table; }

public sealed class StageAt : CutsceneStep { public CutsceneActorKind who = CutsceneActorKind.Center; }

// Devolve a câmera ao jogador (blend de volta para a primeira pessoa) sem terminar a cena.
public sealed class FirstPerson : CutsceneStep { }

public sealed class Title : CutsceneStep
{
    public string title = "";
    public string subtitle = "";
    public float seconds = 4f;
}

public enum PropKind { DropPaper, PickupPaper, ThrowPaper, DropObject }

public sealed class Prop : CutsceneStep { public PropKind kind = PropKind.DropPaper; }

public sealed class Card : CutsceneStep
{
    public string text = "FIM!";
    public float seconds = 3f;
}

public sealed class Credits : CutsceneStep { }

public sealed class Cutscene
{
    public readonly string id;
    public readonly List<CutsceneStep> steps = new List<CutsceneStep>();

    public Cutscene(string id) => this.id = id;
}

// ---------- Diretor ----------

// Roda um roteiro com câmeras do Cinemachine, balões de fala do diálogo existente,
// elenco placeholder e fades do ScreenFader. O jogador fica travado e imune durante
// a cena; no fim tudo volta como estava.
public class CutsceneDirector : MonoBehaviour
{
    private const float CharactersPerSecond = 40f;

    public static CutsceneDirector Instance { get; private set; }
    public static bool IsPlaying => Instance != null && Instance.playing;

    private bool playing;
    private Vector3 stage;
    private float playerHeight = 0.5f;

    private PlayerLook look;
    private CharacterMotor motor;
    private Health health;
    private PlayerHand hand;
    private Rigidbody body;
    private Transform player;
    private Camera mainCamera;
    private CinemachineBrain brain;
    private Transform holdPoint;
    private BossNavmesh boss;

    private CinemachineCamera[] cameras;
    private int cameraCursor;
    private CinemachineCamera activeCamera;
    private Shot activeShot;
    private float shotStart;

    private DialogueBubble bubble;
    private Vector3 bubbleAnchor;
    private float bubbleLift;
    private TextMeshPro card;

    private readonly Dictionary<CutsceneActorKind, CutsceneActor> cast = new Dictionary<CutsceneActorKind, CutsceneActor>();
    private GameObject paper;

    private bool savedLookEnabled;
    private bool savedMotorLocked;
    private bool savedHandEnabled;
    private bool savedInvulnerable;
    private bool savedHoldPointActive;
    private int savedCullingMask;
    private CursorLockMode savedCursorLock;
    private bool savedCursorVisible;
    private CinemachineBlendDefinition savedBlend;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindAnyObjectByType<CutsceneDirector>() != null) return;
        new GameObject("CutsceneDirector").AddComponent<CutsceneDirector>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        CachePlayer();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void CachePlayer()
    {
        look = FindAnyObjectByType<PlayerLook>();
        if (look == null) return;

        player = look.transform;
        motor = player.GetComponent<CharacterMotor>();
        health = player.GetComponent<Health>();
        hand = player.GetComponent<PlayerHand>();
        body = player.GetComponent<Rigidbody>();
        boss = FindAnyObjectByType<BossNavmesh>();

        var collider = player.GetComponent<Collider>();
        if (collider != null)
            playerHeight = Mathf.Clamp(collider.bounds.size.y, 0.12f, 6f);

        mainCamera = Camera.main;
        if (mainCamera == null) return;

        brain = mainCamera.GetComponent<CinemachineBrain>();
        holdPoint = FindDeepChild(mainCamera.transform, "HoldPoint");
    }

    public static CutsceneDirector Ensure()
    {
        if (Instance != null) return Instance;
        return new GameObject("CutsceneDirector").AddComponent<CutsceneDirector>();
    }

    public void Play(Cutscene cutscene)
    {
        if (playing || cutscene == null) return;
        StartCoroutine(Run(cutscene));
    }

    private IEnumerator Run(Cutscene cutscene)
    {
        CachePlayer();
        if (mainCamera == null || player == null)
        {
            Debug.LogWarning("CutsceneDirector: sem câmera principal ou jogador na cena.");
            yield break;
        }

        playing = true;
        stage = player.position;
        EnterState();

        foreach (var step in cutscene.steps)
        {
            if (player == null) break;   // cena trocou no meio da cena

            switch (step)
            {
                case Shot shot:
                    ApplyShot(shot);
                    break;

                case Say line:
                    yield return PlayLine(line);
                    break;

                case Wait wait:
                    yield return new WaitForSeconds(wait.seconds);
                    break;

                case Fade fade:
                    yield return FadeScreen(fade);
                    break;

                case CastSpawn spawn:
                    SpawnCast(spawn.kind);
                    break;

                case CastClear _:
                    ClearCast();
                    break;

                case Act act:
                    DoAct(act);
                    break;

                case BossAct bossAct:
                    DoBossAct(bossAct);
                    break;

                case Move move:
                    MovePlayer(move.target);
                    break;

                case StageAt at:
                    stage = FocusPoint(at.who, out _);
                    break;

                case FirstPerson _:
                    if (activeCamera != null) activeCamera.Priority = 0;
                    activeCamera = null;
                    activeShot = null;
                    break;

                case Title title:
                    yield return ShowTitle(title);
                    break;

                case Prop prop:
                    DoProp(prop.kind);
                    break;

                case Card cardStep:
                    yield return ShowCard(cardStep);
                    break;

                case Credits _:
                    yield return RollCredits();
                    break;
            }
        }

        ExitState();
        playing = false;
    }

    // ---------- Estado do jogador ----------

    private void EnterState()
    {
        savedLookEnabled = look != null && look.enabled;
        savedMotorLocked = motor != null && motor.Locked;
        savedHandEnabled = hand != null && hand.enabled;
        savedInvulnerable = health != null && health.Invulnerable;
        savedHoldPointActive = holdPoint != null && holdPoint.gameObject.activeSelf;
        savedCullingMask = mainCamera.cullingMask;
        savedCursorLock = Cursor.lockState;
        savedCursorVisible = Cursor.visible;
        if (brain != null) savedBlend = brain.DefaultBlend;

        // Mostra o corpo do rato (a layer Player fica escondida na primeira pessoa).
        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0) mainCamera.cullingMask |= 1 << playerLayer;

        if (holdPoint != null) holdPoint.gameObject.SetActive(false);
        if (look != null) look.enabled = false;
        if (motor != null) motor.Locked = true;
        if (hand != null) hand.enabled = false;
        if (health != null) health.Invulnerable = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (brain != null)
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.8f);
    }

    private void ExitState()
    {
        if (activeCamera != null) activeCamera.Priority = 0;
        activeCamera = null;
        activeShot = null;

        if (cameras != null)
            foreach (var camera in cameras)
                if (camera != null) camera.Priority = 0;

        if (mainCamera != null) mainCamera.cullingMask = savedCullingMask;
        if (holdPoint != null) holdPoint.gameObject.SetActive(savedHoldPointActive);
        if (look != null) look.enabled = savedLookEnabled;
        if (motor != null) motor.Locked = savedMotorLocked;
        if (hand != null) hand.enabled = savedHandEnabled;
        if (health != null && !health.IsDead) health.Invulnerable = savedInvulnerable;

        Cursor.lockState = savedCursorLock;
        Cursor.visible = savedCursorVisible;

        if (bubble != null) bubble.Hide();
        if (card != null) Destroy(card.gameObject);
        card = null;
        ClearCast();
        DestroyPaper();
        if (brain != null) brain.DefaultBlend = savedBlend;
    }

    // ---------- Câmera ----------

    private void EnsureCameras()
    {
        if (cameras != null) return;

        cameras = new CinemachineCamera[3];
        var lens = LensSettings.FromCamera(mainCamera);

        for (int i = 0; i < cameras.Length; i++)
        {
            var go = new GameObject("CutsceneCamera" + (i + 1));
            var camera = go.AddComponent<CinemachineCamera>();
            camera.Priority = 0;
            camera.Lens = lens;
            cameras[i] = camera;
        }
    }

    private void ApplyShot(Shot shot)
    {
        EnsureCameras();

        var camera = cameras[cameraCursor];
        cameraCursor = (cameraCursor + 1) % cameras.Length;

        activeShot = shot;
        shotStart = Time.unscaledTime;
        camera.Priority = 200;
        if (activeCamera != null && activeCamera != camera) activeCamera.Priority = 0;
        activeCamera = camera;

        // Posiciona no mesmo frame: o Brain não pode pegar a câmera na origem.
        UpdateShot();
    }

    private void Update()
    {
        if (!playing) return;
        UpdateShot();
        UpdateBubblePosition();
    }

    private void UpdateShot()
    {
        if (activeShot == null || activeCamera == null || mainCamera == null) return;

        Vector3 focus = FocusPoint(activeShot.focus, out float height);
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - shotStart) / Mathf.Max(0.01f, activeShot.duration)));

        Vector3 position = focus + (activeShot.offset + activeShot.drift * k) * height;
        Vector3 lookAt = focus + activeShot.lookOffset * height;

        activeCamera.transform.position = position;
        Vector3 direction = lookAt - position;
        if (direction.sqrMagnitude > 0.0001f)
            activeCamera.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

        var lens = activeCamera.Lens;
        lens.FieldOfView = activeShot.fov;
        activeCamera.Lens = lens;
    }

    private Vector3 FocusPoint(CutsceneActorKind kind, out float height)
    {
        switch (kind)
        {
            case CutsceneActorKind.Player:
                height = playerHeight;
                return player != null ? player.position + Vector3.up * (playerHeight * 0.5f) : stage;

            case CutsceneActorKind.Gatt:
                if (boss != null)
                {
                    height = BossHeight();
                    return BossPoint(height);
                }
                break;

            case CutsceneActorKind.Center:
                break;

            default:
                if (cast.TryGetValue(kind, out var actor) && actor != null)
                {
                    height = actor.Height;
                    return actor.transform.position + Vector3.up * (actor.Height * 0.5f);
                }
                break;
        }

        height = playerHeight;
        return stage + Vector3.up * (playerHeight * 0.5f);
    }

    private float BossHeight()
    {
        if (boss == null) return playerHeight * 4f;

        var collider = boss.GetComponent<Collider>();
        if (collider != null) return Mathf.Clamp(collider.bounds.size.y, 0.5f, 12f);
        return playerHeight * 4f;
    }

    private Vector3 BossPoint(float height) => boss.transform.position + Vector3.up * (height * 0.5f);

    // ---------- Fala ----------

    private IEnumerator PlayLine(Say line)
    {
        Vector3 focus = FocusPoint(line.speaker, out float height);
        bubbleAnchor = focus + Vector3.up * (height * 0.6f);
        bubbleLift = height * 0.12f;

        EnsureBubble();
        bubble.Show(string.IsNullOrEmpty(line.label) ? "" : line.label,
            SpeakerColor(line.speaker), line.text, 36f);
        bubble.Canvas.worldCamera = mainCamera;
        bubble.Hint.text = "";

        int total = bubble.TotalCharacters;
        float revealed = 0f;
        float idle = 0f;

        while (true)
        {
            if (revealed < total)
            {
                revealed += CharactersPerSecond * Time.deltaTime;
                if (revealed > total) revealed = total;
            }

            bubble.SetVisibleCharacters(Mathf.Clamp(Mathf.FloorToInt(revealed), 0, total));
            bool typing = revealed < total;
            bubble.Hint.text = typing ? "" : "[Z] continuar";

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard[Key.X].wasPressedThisFrame && typing) revealed = total;
                if (keyboard[Key.Z].wasPressedThisFrame)
                {
                    if (typing) revealed = total;
                    else break;
                }
            }

            if (revealed >= total) idle += Time.deltaTime;
            else idle = 0f;

            if (idle >= line.hold) break;

            yield return null;
        }

        bubble.Hide();
    }

    private static Color SpeakerColor(CutsceneActorKind kind)
    {
        switch (kind)
        {
            case CutsceneActorKind.Player: return new Color(0.6f, 0.85f, 1f);
            case CutsceneActorKind.Miau1:
            case CutsceneActorKind.Miau2:
            case CutsceneActorKind.Miau3:
            case CutsceneActorKind.Gatt: return new Color(0.95f, 0.62f, 0.55f);
            case CutsceneActorKind.Center: return new Color(0.86f, 0.86f, 0.9f);
            default: return new Color(1f, 0.84f, 0.25f);
        }
    }

    private void EnsureBubble()
    {
        if (bubble != null) return;

        bubble = DialogueBubble.Create("BalaoCutscene", transform, new Vector2(820f, 340f), 0.0016f);
        bubble.Canvas.worldCamera = mainCamera;
    }

    private void UpdateBubblePosition()
    {
        if (bubble == null || mainCamera == null) return;
        if (!bubble.Root.activeSelf) return;

        bubble.PlaceAbove(bubbleAnchor + Vector3.up * bubbleLift, mainCamera);
    }

    private IEnumerator FadeScreen(Fade fade)
    {
        yield return ScreenFader.Instance.FadeTo(fade.toBlack ? 1f : 0f, fade.seconds);
    }

    // ---------- Elenco ----------

    private void SpawnCast(CastSpawnKind kind)
    {
        float ratHeight = Mathf.Clamp(playerHeight * 0.72f, 0.12f, 3f);
        float miauHeight = Mathf.Clamp(playerHeight * 0.95f, 0.16f, 4f);
        float radius = playerHeight * 1.7f + 0.25f;

        if (kind == CastSpawnKind.Bystanders)
        {
            float bossHeight = boss != null ? BossHeight() : playerHeight * 4f;
            radius = bossHeight * 1.35f;
        }

        float[] angles = { -60f, 0f, 60f, 150f };

        if (kind == CastSpawnKind.Leader)
        {
            SpawnActor(CutsceneActorKind.Leader, angles[3], radius * 1.15f, ratHeight * 1.15f, false, new Color(0.78f, 0.73f, 0.66f));
            return;
        }

        if (kind == CastSpawnKind.Bystanders)
        {
            SpawnActor(CutsceneActorKind.Miau1, angles[0], radius, miauHeight, true, new Color(0.26f, 0.32f, 0.45f));
            SpawnActor(CutsceneActorKind.Miau2, angles[1], radius, miauHeight, true, new Color(0.31f, 0.36f, 0.50f));
            SpawnActor(CutsceneActorKind.Miau3, angles[2], radius, miauHeight, true, new Color(0.22f, 0.27f, 0.40f));
            return;
        }

        SpawnActor(CutsceneActorKind.Rat1, angles[0], radius, ratHeight, false, new Color(0.55f, 0.50f, 0.47f));
        SpawnActor(CutsceneActorKind.Rat2, angles[1] + 12f, radius, ratHeight * 0.95f, false, new Color(0.62f, 0.58f, 0.55f));
        SpawnActor(CutsceneActorKind.Rat3, angles[2], radius, ratHeight * 1.02f, false, new Color(0.48f, 0.44f, 0.42f));

        if (kind == CastSpawnKind.RatsAndLeader)
            SpawnActor(CutsceneActorKind.Leader, angles[3], radius * 1.15f, ratHeight * 1.15f, false, new Color(0.78f, 0.73f, 0.66f));
    }

    private void SpawnActor(CutsceneActorKind kind, float angleDegrees, float radius, float height, bool miautriota, Color color)
    {
        float angle = angleDegrees * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        Vector3 point = GroundPoint(stage + offset, height);

        if (cast.TryGetValue(kind, out var previous) && previous != null)
            Destroy(previous.gameObject);

        var actor = CutsceneActor.Create(kind, point, height, miautriota, color);
        actor.Face(stage);
        actor.TransformTarget(player);
        cast[kind] = actor;
    }

    private void ClearCast()
    {
        foreach (var actor in cast.Values)
            if (actor != null) Destroy(actor.gameObject);
        cast.Clear();
    }

    private Vector3 GroundPoint(Vector3 near, float height)
    {
        Vector3 origin = near + Vector3.up * (height * 1.5f + 0.5f);
        if (Physics.Raycast(origin, Vector3.down, out var hit, height * 4f + 4f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point;

        return near;
    }

    private void DoAct(Act step)
    {
        if (step.who == CutsceneActorKind.Gatt)
        {
            if (boss != null) boss.transform.rotation = Quaternion.LookRotation(FlatDirection(boss.transform.position, player.position), Vector3.up);
            return;
        }

        if (!cast.TryGetValue(step.who, out var actor) || actor == null) return;

        switch (step.action)
        {
            case ActorAction.FacePlayer:
                actor.Face(player.position);
                actor.TransformTarget(player);
                break;
            case ActorAction.Hop:
                actor.Hopping = true;
                break;
            case ActorAction.Still:
                actor.Hopping = false;
                break;
            case ActorAction.Flee:
                actor.StartFlee(stage, playerHeight * 3.2f + 1.2f);
                break;
            case ActorAction.StepAside:
                actor.StepAside(stage, playerHeight * 2.6f);
                break;
        }
    }

    private void DoBossAct(BossAct step)
    {
        if (boss == null) return;

        switch (step.action)
        {
            case BossAction.Lock:
                boss.Locked = true;
                break;
            case BossAction.Unlock:
                boss.Locked = false;
                break;
            case BossAction.FacePlayer:
                if (player != null)
                    boss.transform.rotation = Quaternion.LookRotation(FlatDirection(boss.transform.position, player.position), Vector3.up);
                break;
        }
    }

    private static Vector3 FlatDirection(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        direction.y = 0f;
        return direction.sqrMagnitude < 0.0001f ? Vector3.forward : direction.normalized;
    }

    // ---------- Deslocamentos do roteiro ----------

    private void MovePlayer(MoveTarget target)
    {
        Vector3 point;
        if (!TryResolvePlace(target, out point)) return;

        if (TryMovePlayer(point))
            stage = player.position;
    }

    private bool TryResolvePlace(MoveTarget target, out Vector3 point)
    {
        point = stage;

        if (target == MoveTarget.FridgeExit)
        {
            var door = TransitionDoor.Find("geladeira");
            if (door != null && door.ArrivalPoint != null)
            {
                point = door.ArrivalPoint.position;
                return true;
            }
            return false;
        }

        var city = GameObject.Find("Cidade_Mesa");
        if (city == null) return false;

        foreach (var candidate in city.GetComponentsInChildren<Transform>(true))
        {
            if (!candidate.name.StartsWith("Cid_Prato")) continue;
            point = candidate.position;
            return true;
        }

        point = city.transform.position;
        return true;
    }

    private bool TryMovePlayer(Vector3 point)
    {
        if (player == null) return false;
        if (!Physics.Raycast(point + Vector3.up * 2f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore))
            return false;

        Vector3 destination = hit.point + Vector3.up * 0.05f;

        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = destination;
        }

        player.position = destination;
        Physics.SyncTransforms();
        return true;
    }

    // ---------- Texto na tela ----------

    private IEnumerator ShowTitle(Title title) =>
        ShowTextCard($"<size=140%>{title.title}</size>\n<size=85%>{title.subtitle}</size>", title.seconds, 0.11f);

    private IEnumerator ShowCard(Card step) => ShowTextCard(step.text, step.seconds, 0.16f);

    // Cartão de texto preso à câmera: lê como texto de tela sem criar HUD de uGUI.
    private IEnumerator ShowTextCard(string text, float seconds, float worldHeight)
    {
        if (mainCamera == null) yield break;

        if (card != null) Destroy(card.gameObject);
        card = DialogueFont.CreateWorldText("CutsceneCard", mainCamera.transform, text, Color.white, 64f, worldHeight);
        card.alignment = TextAlignmentOptions.Center;
        card.rectTransform.localPosition = new Vector3(0f, 0.02f, 0.6f);
        card.rectTransform.localRotation = Quaternion.identity;

        yield return FadeCard(0f, 1f, 0.6f);
        yield return new WaitForSeconds(Mathf.Max(0f, seconds - 1.2f));
        yield return FadeCard(1f, 0f, 0.6f);

        Destroy(card.gameObject);
        card = null;
    }

    private IEnumerator FadeCard(float from, float to, float seconds)
    {
        if (card == null) yield break;

        Color color = card.color;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            if (card == null) yield break;
            color.a = Mathf.Lerp(from, to, t / seconds);
            card.color = color;
            yield return null;
        }

        if (card == null) yield break;
        color.a = to;
        card.color = color;
    }

    // ---------- Objetos de cena ----------

    private void DoProp(PropKind kind)
    {
        switch (kind)
        {
            case PropKind.DropPaper:
                DestroyPaper();
                paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
                paper.name = "PapelCutscene";
                paper.transform.localScale = new Vector3(playerHeight * 0.22f, 0.004f, playerHeight * 0.3f);
                paper.transform.position = PaperOrigin();
                paper.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                var paperCollider = paper.GetComponent<Collider>();
                if (paperCollider != null)
                {
                    paperCollider.enabled = false;
                    Destroy(paperCollider);
                }
                paper.GetComponent<Renderer>().sharedMaterial = CutsceneActor.MakeMaterial(new Color(0.92f, 0.9f, 0.84f));
                break;

            case PropKind.PickupPaper:
                if (paper == null) break;
                paper.transform.position = player.position + player.forward * (playerHeight * 0.3f) + Vector3.up * (playerHeight * 0.55f);
                break;

            case PropKind.ThrowPaper:
                DestroyPaper();
                break;

            case PropKind.DropObject:
                var dropped = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dropped.name = "ObjetoCutscene";
                dropped.transform.localScale = Vector3.one * (playerHeight * 0.18f);
                dropped.transform.position = stage + player.forward * (playerHeight * 3.2f) + Vector3.up * (playerHeight * 3.5f);
                dropped.GetComponent<Renderer>().sharedMaterial = CutsceneActor.MakeMaterial(new Color(0.35f, 0.33f, 0.3f));
                var droppedBody = dropped.AddComponent<Rigidbody>();
                droppedBody.mass = 0.05f;
                droppedBody.linearDamping = 0.2f;
                Destroy(dropped, 8f);
                break;
        }
    }

    private Vector3 PaperOrigin()
    {
        if (cast.TryGetValue(CutsceneActorKind.Miau1, out var actor) && actor != null)
            return actor.transform.position + actor.transform.right * (playerHeight * 0.4f) + Vector3.up * 0.01f;

        return stage + Vector3.up * 0.01f;
    }

    private void DestroyPaper()
    {
        if (paper != null) Destroy(paper);
        paper = null;
    }

    // ---------- Créditos ----------

    private IEnumerator RollCredits()
    {
        var canvasGo = new GameObject("CreditosCutscene", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 998;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var background = new GameObject("Fundo", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(canvasGo.transform, false);
        var backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;
        var image = background.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;

        var textGo = new GameObject("Texto", typeof(RectTransform));
        textGo.transform.SetParent(canvasGo.transform, false);
        var text = textGo.AddComponent<TextMeshProUGUI>();
        text.font = DialogueFont.Default;
        text.fontSize = 44f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.92f, 0.9f, 0.85f);
        text.raycastTarget = false;
        text.text = CreditsText;

        var rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(1400f, 1400f);

        const float travel = 2600f;
        const float speed = 110f;
        float duration = travel / speed;

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            rect.anchoredPosition = new Vector2(0f, Mathf.Lerp(-1400f, 1200f, t / duration));
            yield return null;
        }

        yield return ScreenFader.Instance.FadeTo(1f, 1.2f);
        Destroy(canvasGo);

        // A cena do menu tem o fundo escuro do ScreenFader; ao carregar ela clareia sozinha.
        if (Application.CanStreamedLevelBeLoaded("MainMenu"))
        {
            playing = false;
            SceneManager.LoadScene("MainMenu");
        }
    }

    private const string CreditsText =
        "<size=60%>PROJETO ACTION</size>\n\n\n" +
        "<size=45%>Um rato. Uma cozinha.\nMuitos Miautriotas.</size>\n\n\n\n" +
        "<size=38%>ELENCO</size>\n" +
        "Rato 1 - Rato 2 - Rato 3\nRato Líder\nDonald Gatt\n\n\n" +
        "<size=38%>EQUIPE</size>\n" +
        "Design e programação — Projeto Action\n" +
        "Cenas e sistemas — Projeto Action\n\n\n\n" +
        "<size=50%>Obrigado por jogar!</size>";

    // ---------- util ----------

    private static Transform FindDeepChild(Transform parent, string childName)
    {
        foreach (var child in parent.GetComponentsInChildren<Transform>(true))
            if (child.name == childName) return child;
        return null;
    }
}
