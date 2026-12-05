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
    Gatt,
    Gate,
    Vent,
    Encounter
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

public enum CastSpawnKind { Rats, RatsAndLeader, Leader, Bystanders, Party }

public sealed class CastSpawn : CutsceneStep { public CastSpawnKind kind = CastSpawnKind.Rats; }

public sealed class CastClear : CutsceneStep { }

public enum ActorAction { FacePlayer, Hop, Still, Flee, StepAside, Approach, LookAtVent }

public sealed class Act : CutsceneStep
{
    public CutsceneActorKind who;
    public ActorAction action = ActorAction.FacePlayer;
}

public enum BossAction { Lock, Unlock, FaceAway, FacePlayer, Kneel, Collapse, Seal, Unseal }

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

public enum PropKind { DropPaper, PickupPaper, ThrowPaper, RunFromStove, DropObject }

public sealed class Prop : CutsceneStep { public PropKind kind = PropKind.DropPaper; }

public sealed class Card : CutsceneStep
{
    public string text = "FIM!";
    public float seconds = 3f;
}

public sealed class Credits : CutsceneStep { }
public sealed class Celebration : CutsceneStep { }

public sealed class Machinery : CutsceneStep
{
    public bool fridge;
}

public sealed class Cutscene
{
    public readonly string id;
    public readonly List<CutsceneStep> steps = new List<CutsceneStep>();

    public Cutscene(string id) => this.id = id;
}

// ---------- Diretor ----------

// Coordena os planos de Cinemachine, o elenco, o diálogo e as transições do roteiro.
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

    private CutsceneOverlay overlay;

    private readonly Dictionary<CutsceneActorKind, CutsceneActor> cast = new Dictionary<CutsceneActorKind, CutsceneActor>();
    private GameObject paper;
    private TransitionDoor arenaDoor;
    private GameObject arenaGate;

    private bool savedLookEnabled;
    private bool savedMotorLocked;
    private bool savedHandEnabled;
    private bool savedInvulnerable;
    private bool savedHoldPointActive;
    private int savedCullingMask;
    private CursorLockMode savedCursorLock;
    private bool savedCursorVisible;
    private CinemachineBlendDefinition savedBlend;
    private readonly List<Canvas> hiddenHud = new();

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
        if (boss != null) arenaDoor = NearestDoor("chefao", boss.transform.position);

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

    public void Play(Cutscene cutscene, System.Action onComplete = null)
    {
        if (playing || cutscene == null) return;
        StartCoroutine(Run(cutscene, onComplete));
    }

    private IEnumerator Run(Cutscene cutscene, System.Action onComplete)
    {
        CachePlayer();
        if (mainCamera == null || player == null || brain == null)
        {
            Debug.LogWarning("CutsceneDirector: sem jogador, câmera principal ou Cinemachine Brain.");
            yield break;
        }

        playing = true;
        stage = player.position;
        EnterState();
        if (cutscene.id == "geladeira") GroundFridgeStage();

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
                    yield return new WaitForSecondsRealtime(wait.seconds);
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
                    yield return DoAct(act);
                    break;

                case BossAct bossAct:
                    yield return DoBossAct(bossAct);
                    break;

                case Move move:
                    MovePlayer(move.target);
                    break;

                case StageAt at:
                    stage = FocusPoint(at.who, out _);
                    break;

                case FirstPerson _:
                    ReturnCamera();
                    break;

                case Title title:
                    yield return ShowTitle(title);
                    break;

                case Prop prop:
                    yield return DoProp(prop.kind);
                    break;

                case Card cardStep:
                    yield return ShowCard(cardStep);
                    break;

                case Credits _:
                    yield return RollCredits();
                    yield break;

                case Machinery machinery:
                    yield return StartMachinery(machinery.fridge);
                    break;

                case Celebration _:
                    var track = Resources.Load<AudioClip>("CutsceneCelebration");
                    if (track != null)
                    {
                        var source = GetComponent<AudioSource>();
                        if (source == null) source = gameObject.AddComponent<AudioSource>();
                        source.playOnAwake = false;
                        source.spatialBlend = 0f;
                        source.PlayOneShot(track, .65f);
                    }
                    break;
            }
        }

        ExitState();
        playing = false;
        if (player != null) onComplete?.Invoke();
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

        foreach (var canvas in FindObjectsByType<Canvas>())
        {
            if (!canvas.enabled || canvas.renderMode != RenderMode.ScreenSpaceCamera
                || canvas.worldCamera != mainCamera) continue;
            canvas.enabled = false;
            hiddenHud.Add(canvas);
        }

        if (brain != null)
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
    }

    private void ExitState()
    {
        ReturnCamera();

        if (mainCamera != null) mainCamera.cullingMask = savedCullingMask;
        if (holdPoint != null) holdPoint.gameObject.SetActive(savedHoldPointActive);
        if (look != null) look.enabled = savedLookEnabled;
        if (motor != null) motor.Locked = savedMotorLocked;
        if (hand != null) hand.enabled = savedHandEnabled;
        if (health != null && !health.IsDead) health.Invulnerable = savedInvulnerable;
        foreach (var canvas in hiddenHud)
            if (canvas != null) canvas.enabled = true;
        hiddenHud.Clear();

        Cursor.lockState = savedCursorLock;
        Cursor.visible = savedCursorVisible;

        if (overlay != null) overlay.HideLine();
        ClearCast();
        DestroyPaper();
        if (brain != null) brain.DefaultBlend = savedBlend;
    }

    // ---------- Câmera ----------

    private void ReturnCamera()
    {
        if (activeCamera == null) return;
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, .65f);
        activeCamera.enabled = false;
        activeCamera = null;
        activeShot = null;
        mainCamera.cullingMask = savedCullingMask;
    }

    private void EnsureCameras()
    {
        if (cameras != null) return;

        cameras = new CinemachineCamera[3];
        var lens = LensSettings.FromCamera(mainCamera);

        for (int i = 0; i < cameras.Length; i++)
        {
            var go = new GameObject("CutsceneCamera" + (i + 1));
            go.transform.SetParent(transform, false);
            var camera = go.AddComponent<CinemachineCamera>();
            camera.enabled = false;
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
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
        camera.Priority = 200;
        camera.enabled = true;
        if (activeCamera != null && activeCamera != camera) activeCamera.enabled = false;
        int layer = LayerMask.NameToLayer("Player");
        if (layer >= 0) mainCamera.cullingMask |= 1 << layer;
        activeCamera = camera;

        // Posiciona no mesmo frame: o Brain não pode pegar a câmera na origem.
        UpdateShot();
    }

    private void Update()
    {
        if (!playing) return;
        UpdateShot();
    }

    private void UpdateShot()
    {
        if (activeShot == null || activeCamera == null || mainCamera == null) return;

        Vector3 focus = FocusPoint(activeShot.focus, out float height);
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - shotStart) / Mathf.Max(0.01f, activeShot.duration)));

        Vector3 position = focus + (activeShot.offset + activeShot.drift * k) * height;
        Vector3 lookAt = focus + activeShot.lookOffset * height;

        Vector3 arm = position - focus;
        if (Physics.Raycast(focus, arm.normalized, out var obstacle, arm.magnitude,
                ~0, QueryTriggerInteraction.Ignore)
            && obstacle.collider.attachedRigidbody == null
            && obstacle.collider.GetComponentInParent<BossNavmesh>() == null)
        {
            float clearance = mainCamera.nearClipPlane + 0.05f;
            Vector3 best = arm.normalized * Mathf.Max(clearance, obstacle.distance - clearance);
            for (int i = 1; i <= 7; i++)
            {
                Vector3 alternate = Quaternion.Euler(0f, 45f * i, 0f) * arm;
                float distance = alternate.magnitude;
                if (Physics.Raycast(focus, alternate.normalized, out var wall, distance,
                        ~0, QueryTriggerInteraction.Ignore)
                    && wall.collider.GetComponentInParent<BossNavmesh>() == null)
                    distance = Mathf.Max(clearance, wall.distance - clearance);
                if (distance > best.magnitude) best = alternate.normalized * distance;
                if (distance >= arm.magnitude - clearance) break;
            }
            position = focus + best;
        }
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

            case CutsceneActorKind.Gate:
                height = playerHeight;
                return arenaDoor != null ? arenaDoor.transform.position : stage;
            case CutsceneActorKind.Vent:
                height = playerHeight * 1.5f;
                var vent = NearestDoor("ventilacao", stage);
                return vent != null ? vent.transform.position : stage;
            case CutsceneActorKind.Encounter:
                if (boss != null)
                {
                    Vector3 playerCenter = player.position + Vector3.up * playerHeight * .5f;
                    Vector3 bossCenter = BossPoint(BossHeight());
                    height = Mathf.Max(BossHeight(), Vector3.Distance(playerCenter, bossCenter) * .42f);
                    return (playerCenter + bossCenter) * .5f;
                }
                break;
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
        var hud = Overlay();
        hud.ShowLine(SpeakerName(line.speaker, line.label), SpeakerColor(line.speaker), line.text);

        float elapsed = 0f;
        int total = line.text.Length;
        float readTime = total / CharactersPerSecond + Mathf.Max(2f, total / 24f + line.hold);
        bool complete = false;
        while (elapsed < readTime)
        {
            var keyboard = Keyboard.current;
            bool advance = keyboard != null && (keyboard.zKey.wasPressedThisFrame
                || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);
            bool reveal = keyboard != null && keyboard.xKey.wasPressedThisFrame;

            if (advance || reveal) FeedbackBus.Raise(FeedbackCue.DialogueAdvance, player.position);
            if (advance && complete) break;
            int visible = complete || advance || reveal ? total : Mathf.FloorToInt(elapsed * CharactersPerSecond);
            complete = visible >= total;
            hud.Reveal(Mathf.Min(total, visible), complete);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        hud.HideLine();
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

    private CutsceneOverlay Overlay()
    {
        if (overlay == null) overlay = CutsceneOverlay.Create(transform);
        return overlay;
    }

    private IEnumerator FadeScreen(Fade fade)
    {
        yield return ScreenFader.Instance.FadeTo(fade.toBlack ? 1f : 0f, fade.seconds);
    }

    private IEnumerator StartMachinery(bool fridge)
    {
        FeedbackPopups.Sound(fridge ? "VentClose" : "Fire", stage);
        if (!fridge)
        {
            yield return new WaitForSecondsRealtime(1f);
            yield break;
        }

        var lights = new List<Light>();
        var intensities = new List<float>();
        foreach (var light in FindObjectsByType<Light>())
        {
            if (light.type == LightType.Directional || !light.isActiveAndEnabled
                || (light.transform.position - stage).sqrMagnitude > 225f) continue;
            lights.Add(light);
            intensities.Add(light.intensity);
        }

        for (float elapsed = 0f; elapsed < 1.5f; elapsed += Time.unscaledDeltaTime)
        {
            float ramp = Mathf.Clamp01(elapsed / 1.5f);
            float pulse = Mathf.Lerp(.65f + .18f * Mathf.Sin(elapsed * 13f), 1f, ramp);
            for (int i = 0; i < lights.Count; i++) lights[i].intensity = intensities[i] * pulse;
            yield return null;
        }
        for (int i = 0; i < lights.Count; i++) lights[i].intensity = intensities[i];
    }

    // ---------- Elenco ----------

    private void SpawnCast(CastSpawnKind kind)
    {
        float ratHeight = Mathf.Clamp(playerHeight * 0.72f, 0.12f, 3f);
        float miauHeight = Mathf.Clamp(playerHeight * 0.95f, 0.16f, 4f);
        float radius = playerHeight * 1.7f + 0.25f;

        if (kind == CastSpawnKind.Bystanders)
        {
            float bossHeight = boss != null && (boss.transform.position - stage).sqrMagnitude < 36f
                ? BossHeight() : playerHeight;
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

        if (kind == CastSpawnKind.RatsAndLeader || kind == CastSpawnKind.Party)
            SpawnActor(CutsceneActorKind.Leader, angles[3], radius * 1.15f, ratHeight * 1.15f, false, new Color(0.78f, 0.73f, 0.66f));

        if (kind == CastSpawnKind.Party)
        {
            if (cast.TryGetValue(CutsceneActorKind.Rat1, out var first)) first.CarryFood();
            if (cast.TryGetValue(CutsceneActorKind.Rat3, out var third)) third.CarryFood();
        }
    }

    private void SpawnActor(CutsceneActorKind kind, float angleDegrees, float radius, float height, bool miautriota, Color color)
    {
        float angle = angleDegrees * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        if (!TryGroundPoint(stage, offset, height, out Vector3 point)) return;

        if (cast.TryGetValue(kind, out var previous) && previous != null)
            Destroy(previous.gameObject);

        var actor = CutsceneActor.Create(kind, point, height, miautriota, color);
        actor.name = SpeakerName(kind, kind.ToString());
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

    private bool TryGroundPoint(Vector3 center, Vector3 offset, float height, out Vector3 point)
    {
        for (int i = 0; i < 12; i++)
        {
            Vector3 candidate = center + Quaternion.Euler(0f, 30f * (i % 6), 0f)
                * offset * (i < 6 ? 1f : 0.55f);
            Vector3 origin = candidate + Vector3.up * (height + 0.5f);
            if (!Physics.Raycast(origin, Vector3.down, out var hit, height * 5f + 6f,
                    ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.65f) continue;
            if (hit.collider.attachedRigidbody != null || hit.collider.GetComponentInParent<BossNavmesh>() != null)
                continue;
            point = hit.point;
            return true;
        }
        point = default;
        return false;
    }

    private IEnumerator DoAct(Act step)
    {
        if (step.action == ActorAction.LookAtVent)
        {
            var vent = NearestDoor("ventilacao", stage);
            if (vent != null && step.who == CutsceneActorKind.Player)
                look.ResetLook(Quaternion.LookRotation(FlatDirection(player.position, vent.transform.position)).eulerAngles.y);
            yield break;
        }

        if (!cast.TryGetValue(step.who, out var actor) || actor == null) yield break;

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
            case ActorAction.Approach:
                yield return actor.Approach(player.position);
                break;
        }
    }

    private IEnumerator DoBossAct(BossAct step)
    {
        if (boss == null) yield break;
        var animation = boss.GetComponent<BossAnimationDriver>();
        switch (step.action)
        {
            case BossAction.Lock:
                boss.Locked = true;
                break;
            case BossAction.Unlock:
                boss.Locked = false;
                break;
            case BossAction.FaceAway:
                boss.transform.rotation = Quaternion.LookRotation(FlatDirection(player.position, boss.transform.position));
                break;
            case BossAction.FacePlayer:
                Quaternion start = boss.transform.rotation;
                Quaternion target = Quaternion.LookRotation(FlatDirection(boss.transform.position, player.position));
                for (float t = 0f; t < .8f; t += Time.unscaledDeltaTime)
                {
                    boss.transform.rotation = Quaternion.Slerp(start, target, Mathf.SmoothStep(0f, 1f, t / .8f));
                    yield return null;
                }
                boss.transform.rotation = target;
                break;
            case BossAction.Kneel:
                if (animation != null) animation.SetCinematicStun(true);
                break;
            case BossAction.Collapse:
                if (animation != null) animation.PlayDefeat();
                break;
            case BossAction.Seal:
                yield return SealArena();
                break;
            case BossAction.Unseal:
                if (arenaDoor != null) arenaDoor.enabled = true;
                if (arenaGate != null) Destroy(arenaGate);
                break;
        }
    }

    internal void RestoreArenaSeal()
    {
        CachePlayer();
        StartCoroutine(SealArena(true));
    }

    private IEnumerator SealArena(bool immediate = false)
    {
        if (arenaDoor == null || arenaGate != null) yield break;
        var barrier = arenaDoor.GetComponent<Collider>();
        if (barrier == null) yield break;

        arenaDoor.enabled = false;
        var bounds = barrier.bounds;
        arenaGate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        arenaGate.name = "Grade da arena";
        arenaGate.transform.SetParent(transform, true);
        arenaGate.GetComponent<Collider>().enabled = false;
        arenaGate.GetComponent<Renderer>().sharedMaterial = CutsceneActor.MakeMaterial(new Color(.25f, .29f, .34f));
        arenaGate.transform.localScale = new Vector3(bounds.size.x, bounds.size.y, bounds.size.z * .4f);
        Vector3 closed = bounds.center + Vector3.back * bounds.extents.z;
        if (immediate)
        {
            arenaGate.transform.position = closed;
            yield break;
        }
        Vector3 open = closed + Vector3.up * bounds.size.y;
        FeedbackPopups.Sound("VentClose", closed);
        for (float t = 0f; t < 1.3f; t += Time.unscaledDeltaTime)
        {
            arenaGate.transform.position = Vector3.Lerp(open, closed, Mathf.SmoothStep(0f, 1f, t / 1.3f));
            yield return null;
        }
        arenaGate.transform.position = closed;
    }

    private static Vector3 FlatDirection(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        direction.y = 0f;
        return direction.sqrMagnitude < 0.0001f ? Vector3.forward : direction.normalized;
    }

    // ---------- Deslocamentos do roteiro ----------

    private void GroundFridgeStage()
    {
        if (TryGroundPoint(stage, player.right * playerHeight, playerHeight, out var ground)
            && Mathf.Abs(ground.y - stage.y) < playerHeight * 2f) return;

        foreach (var puzzle in FindObjectsByType<IcePuzzle>())
        {
            Vector3 candidate = puzzle.transform.position + Vector3.back * 2f;
            if (!TryGroundPoint(candidate, Vector3.right, playerHeight, out ground)) continue;
            if (Mathf.Abs(ground.y - candidate.y) > 2f) continue;
            if (!TryMovePlayer(ground)) continue;
            stage = player.position;
            return;
        }
    }

    private void MovePlayer(MoveTarget target)
    {
        Vector3 point;
        if (!TryResolvePlace(target, out point)) return;

        if (TryMovePlayer(point))
        {
            stage = player.position;
            var destination = NearestDoor(target == MoveTarget.Table ? "ventilacao" : "fogao", stage);
            if (destination != null)
                look.ResetLook(Quaternion.LookRotation(FlatDirection(stage, destination.transform.position)).eulerAngles.y);
        }
    }

    private bool TryResolvePlace(MoveTarget target, out Vector3 point)
    {
        point = stage;

        if (target == MoveTarget.FridgeExit)
        {
            TransitionDoor inside = NearestDoor("geladeira", stage);
            TransitionDoor door = null;
            foreach (var candidate in FindObjectsByType<TransitionDoor>())
                if (candidate.DoorId == "geladeira" && candidate != inside) door = candidate;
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
            if (candidate.name != "Cid_Prato_154") continue;
            point = candidate.position;
            return true;
        }

        point = city.transform.position;
        return true;
    }

    internal static TransitionDoor NearestDoor(string id, Vector3 position)
    {
        TransitionDoor nearest = null;
        float distance = float.PositiveInfinity;
        foreach (var door in FindObjectsByType<TransitionDoor>())
        {
            if (door.DoorId != id || door.ArrivalPoint == null) continue;
            float candidate = (door.transform.position - position).sqrMagnitude;
            if (candidate >= distance) continue;
            distance = candidate;
            nearest = door;
        }
        return nearest;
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
        ShowTextCard($"<size=135%>{title.title}</size>\n<size=80%>{title.subtitle}</size>", title.seconds);

    private IEnumerator ShowCard(Card step) => ShowTextCard(step.text, step.seconds, 1f);

    private IEnumerator ShowTextCard(string text, float seconds, float background = 0f)
    {
        var hud = Overlay();
        if (background > 0f)
        {
            hud.ShowEnding();
            yield return ScreenFader.Instance.FadeTo(0f, 0f);
        }
        for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
        {
            float alpha = Mathf.Clamp01(Mathf.Min(elapsed, seconds - elapsed) / .45f);
            hud.SetCard(text, alpha);
            yield return null;
        }
        hud.SetCard("", 0f);
    }

    // ---------- Objetos de cena ----------

    private IEnumerator DoProp(PropKind kind)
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
                Vector3 direction = FlatDirection(player.position, paper.transform.position);
                Vector3 approach = paper.transform.position - direction * (playerHeight * .7f);
                player.rotation = Quaternion.LookRotation(direction);
                yield return MoveOnFloor(approach, 1.1f);
                paper.transform.position = player.position + player.forward * (playerHeight * .35f) + Vector3.up * (playerHeight * .55f);
                paper.transform.rotation = Quaternion.LookRotation(player.forward) * Quaternion.Euler(65f, 0f, 0f);
                break;

            case PropKind.ThrowPaper:
                if (paper == null) break;
                var lava = FindAnyObjectByType<LavaPool>();
                Vector3 from = paper.transform.position;
                Vector3 to = lava != null ? lava.transform.position : from + player.forward * playerHeight * 4f;
                if (lava != null && lava.TryGetComponent<Collider>(out var pool)) to.y = pool.bounds.max.y;
                if (lava != null) player.rotation = Quaternion.LookRotation(FlatDirection(from, to));
                paper.transform.localScale *= .55f;
                for (float t = 0f; t < .85f; t += Time.unscaledDeltaTime)
                {
                    float k = t / .85f;
                    paper.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * playerHeight);
                    paper.transform.Rotate(220f * Time.unscaledDeltaTime, 0f, 0f);
                    yield return null;
                }
                DestroyPaper();
                break;

            case PropKind.RunFromStove:
                var door = NearestDoor("fogao", player.position);
                if (door != null)
                {
                    Vector3 run = FlatDirection(player.position, door.transform.position);
                    player.rotation = Quaternion.LookRotation(run);
                    yield return MoveOnFloor(player.position + run * playerHeight * 3f, .85f);
                }
                break;

            case PropKind.DropObject:
                var dropped = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dropped.name = "ObjetoCutscene";
                dropped.transform.localScale = Vector3.one * (playerHeight * 0.18f);
                dropped.transform.position = FocusPoint(CutsceneActorKind.Vent, out _) + Vector3.right * .6f;
                dropped.GetComponent<Renderer>().sharedMaterial = CutsceneActor.MakeMaterial(new Color(0.35f, 0.33f, 0.3f));
                var droppedBody = dropped.AddComponent<Rigidbody>();
                droppedBody.mass = 0.05f;
                droppedBody.linearDamping = 0.2f;
                FeedbackPopups.Sound("Impact", dropped.transform.position);
                Destroy(dropped, 8f);
                break;
        }
    }

    private IEnumerator MoveOnFloor(Vector3 destination, float seconds)
    {
        Vector3 start = player.position;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            Vector3 point = Vector3.Lerp(start, destination, t / seconds);
            if (TryGroundPoint(point, Vector3.zero, playerHeight, out var ground)
                && Mathf.Abs(ground.y - player.position.y) < playerHeight * .35f)
            {
                point.y = ground.y + .05f;
                if (body != null) body.position = point;
                player.position = point;
            }
            yield return null;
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
        canvasGo.transform.SetParent(transform, false);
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
        text.text = Resources.Load<TextAsset>("CutsceneCredits")?.text ?? "Obrigado por jogar!";

        var rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        Canvas.ForceUpdateCanvases();
        float width = ((RectTransform)canvas.transform).rect.width * 0.92f;
        float height = text.GetPreferredValues(text.text, width, Mathf.Infinity).y + 80f;
        rect.sizeDelta = new Vector2(width, height);

        float travel = height + ((RectTransform)canvas.transform).rect.height;
        const float speed = 110f;
        float duration = travel / speed;

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            rect.anchoredPosition = new Vector2(0f, -height + travel * (t / duration));
            yield return null;
        }

        yield return ScreenFader.Instance.FadeTo(1f, 1.2f);
        Destroy(canvasGo);

        // A cena do menu tem o fundo escuro do ScreenFader; ao carregar ela clareia sozinha.
        if (overlay != null) Destroy(overlay.gameObject);
        ExitState();
        playing = false;
        if (Application.CanStreamedLevelBeLoaded("MainMenu")) SceneManager.LoadScene("MainMenu");
        else yield return ScreenFader.Instance.FadeTo(0f, .6f);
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

    private readonly Dictionary<CutsceneActorKind, string> ratNames = new();
    private List<string> availableNames;

    private string SpeakerName(CutsceneActorKind kind, string original)
    {
        if (kind != CutsceneActorKind.Rat1 && kind != CutsceneActorKind.Rat2
            && kind != CutsceneActorKind.Rat3 && kind != CutsceneActorKind.Leader
            && kind != CutsceneActorKind.Miau1 && kind != CutsceneActorKind.Miau2
            && kind != CutsceneActorKind.Miau3 && kind != CutsceneActorKind.Player) return original;
        if (ratNames.TryGetValue(kind, out string name)) return name;
        availableNames ??= new List<string>((Resources.Load<TextAsset>("CutsceneNames")?.text ?? "").Split(
            new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries));
        if (availableNames.Count == 0) return original;
        int index = UnityEngine.Random.Range(0, availableNames.Count);
        name = "Rato " + availableNames[index];
        availableNames.RemoveAt(index);
        ratNames.Add(kind, name);
        return name;
    }

    private static Transform FindDeepChild(Transform parent, string childName)
    {
        foreach (var child in parent.GetComponentsInChildren<Transform>(true))
            if (child.name == childName) return child;
        return null;
    }
}
