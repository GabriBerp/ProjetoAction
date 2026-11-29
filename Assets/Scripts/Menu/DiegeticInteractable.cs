using UnityEngine;
using UnityEngine.Events;

// Objeto do mundo que responde a "olhar + E", sem cursor e sem botao de tela (ADR-0006).
// Quem decide o foco e o DiegeticInteractor do jogador: so um prompt fica aceso por vez.
public class DiegeticInteractable : MonoBehaviour
{
    [Header("Prompt")]
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.24f, 0f);
    [SerializeField] private float promptHeight = 0.045f;
    [SerializeField] private string idleLabel = "Usar";
    [Tooltip("Mostrado no lugar do prompt quando o objeto nao esta disponivel.")]
    [SerializeField] private string lockedLabel = "";

    [Header("Cores")]
    [SerializeField] private Color promptColor = new Color(0.96f, 0.94f, 0.86f);
    [SerializeField] private Color lockedColor = new Color(1f, 0.72f, 0.35f);

    [Header("Eventos")]
    // Inicializados aqui: componente criado por codigo recebe o campo nulo,
    // e UnityEvent nulo quebra o listener persistente montado no Editor.
    public UnityEvent onActivated = new UnityEvent();
    public UnityEvent onFocused = new UnityEvent();
    public UnityEvent onUnfocused = new UnityEvent();

    private DiegeticLabel prompt;
    private bool focused;

    public bool CanInteract { get; set; } = true;
    public bool Focused => focused;
    public string IdleLabel => idleLabel;

    private void Awake()
    {
        BuildPrompt();
    }

    // Chamado apenas pelo interactor do jogador.
    public void SetFocused(bool value)
    {
        if (focused == value) return;

        focused = value;
        RefreshPrompt();

        if (focused) onFocused?.Invoke();
        else onUnfocused?.Invoke();
    }

    public void Activate()
    {
        if (!CanInteract) return;
        onActivated?.Invoke();
    }

    public void SetLabels(string idle, string locked)
    {
        idleLabel = idle ?? "";
        lockedLabel = locked ?? "";
        RefreshPrompt();
    }

    public void SetPrompt(Vector3 offset, float height)
    {
        promptOffset = offset;
        promptHeight = Mathf.Max(0.005f, height);

        if (prompt == null) return;
        prompt.SetOffset(promptOffset);
        prompt.SetWorldHeight(promptHeight);
    }

    private void RefreshPrompt()
    {
        if (prompt == null) return;

        bool available = CanInteract;
        prompt.SetColor(available ? promptColor : lockedColor);
        prompt.SetText(available
            ? DiegeticInteractor.FormatPrompt(idleLabel)
            : string.IsNullOrEmpty(lockedLabel) ? idleLabel : lockedLabel);
        prompt.SetVisible(focused);
    }

    private void BuildPrompt()
    {
        if (prompt != null) return;

        var go = new GameObject("Prompt");
        go.transform.SetParent(transform, false);

        prompt = go.AddComponent<DiegeticLabel>();
        prompt.SetOffset(promptOffset);
        prompt.SetWorldHeight(promptHeight);
        prompt.SetVisibleOnStart(false);
        prompt.SetText(DiegeticInteractor.FormatPrompt(idleLabel));
        prompt.SetVisible(false);
    }
}
