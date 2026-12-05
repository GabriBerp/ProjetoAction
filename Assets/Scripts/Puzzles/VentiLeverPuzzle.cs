using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class VentiLeverPuzzle : MonoBehaviour
{
    [SerializeField] private DoorPuzzle[] doors;
    [Header("Interacao")]
    [SerializeField] private Key interactKey = Key.E;
    [SerializeField] private float interactRange = 3.5f;
    [SerializeField] private string promptLabel = "Interagir com Botão";
    [Header("Layout")]
    [Tooltip("Altura do texto da plaquinha, no mundo.")]
    [SerializeField] private float plateHeight = 0.2f;
    [SerializeField] private float pedestalTop = 0.28f;

    private static readonly Color PromptColor = new Color(0.95f, 0.95f, 0.9f);
    private Vector3 HeadPoint() => transform.position + Vector3.up * (pedestalTop + 0.35f);
    private bool focused;
    private Transform prompt;
    private Transform selectedText;
    private Transform view;
    private static Transform playerRoot;

    void ChangeDoors()
    {
        FeedbackBus.Raise(FeedbackCue.ButtonPressed, transform.position);
        foreach (DoorPuzzle door in doors)
        {
            if (door == null) continue;
            door.Change();
            FeedbackPopups.Sound(door.IsOpened ? "VentOpen" : "VentClose", door.transform.position);
        }
    }

    void Start()
    {
        BuildPrompt();
    }

  private void Update()
    {
        var cam = Camera.main;
        if (cam == null) return;

        view = cam.transform;

        bool looking = !DialogueDirector.PlayerBusy && !SaveLoader.Loading
            && !SavePanel.IsOpen && !TransitionDoor.Busy && IsLookedAt(cam);
        SetFocused(looking);

        if (looking && Keyboard.current != null && Keyboard.current[interactKey].wasPressedThisFrame)
            ChangeDoors();
    }

    private void LateUpdate()
    {
        if (view == null) return;

        // Textos flutuantes acompanham a camera; a plaquinha fica parada, virada para a entrada.
        FaceCamera(prompt);
        FaceCamera(selectedText);
    }

    private static TextMeshPro CreateLabel(string name, Transform parent, string content, Color color, float worldHeight)
    {
        var text = DialogueFont.CreateWorldText(name, parent, content, color, 44f, worldHeight);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.rectTransform.sizeDelta = new Vector2(24f, 2f);
        text.ForceMeshUpdate();

        float natural = text.bounds.size.y;
        if (natural > 0.0001f)
            text.transform.localScale = Vector3.one * (worldHeight / natural);

        return text;
    }

    private void BuildPrompt()
    {
        var text = CreateLabel("Prompt", transform, $"[{interactKey}] {promptLabel}", PromptColor, 0.18f);
        prompt = text.transform;
        prompt.position = HeadPoint() + Vector3.up * 0.4f;
        prompt.gameObject.SetActive(false);
    }

    private bool IsLookedAt(Camera cam)
    {
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        var hits = Physics.RaycastAll(ray, interactRange, ~0, QueryTriggerInteraction.Collide);
        if (hits.Length == 0) return false;

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        var player = PlayerRoot();
        foreach (var hit in hits)
        {
            var collider = hit.collider;
            if (collider == null) continue;
            if (player != null && collider.transform.IsChildOf(player)) continue;

            return collider.gameObject == gameObject || collider.transform.IsChildOf(transform);
        }

        return false;
    }

    private static Transform PlayerRoot()
    {
        if (playerRoot != null) return playerRoot;

        var look = FindAnyObjectByType<PlayerLook>();
        playerRoot = look != null ? look.transform : null;
        return playerRoot;
    }

    private void SetFocused(bool value)
    {
        if (focused == value) return;

        focused = value;
        if (prompt != null) prompt.gameObject.SetActive(value);
    }

    private void FaceCamera(Transform target)
    {
        if (target == null || !target.gameObject.activeSelf) return;

        // O texto 3D do TMP le para o lado -Z: o +Z aponta para tras do leitor.
        target.rotation = Quaternion.LookRotation(target.position - view.position, Vector3.up);
    }

}
