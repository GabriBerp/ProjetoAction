using TMPro;
using UnityEngine;

// Superficie de texto world-space do esconderijo: plaquinha, visor ou prompt.
// Uma informacao por superficie, legivel sob a camera do rato (ADR-0006).
public class DiegeticLabel : MonoBehaviour
{
    [SerializeField] private string text = "";
    [SerializeField] private Color color = new Color(0.96f, 0.94f, 0.86f);
    [Tooltip("Altura das letras no mundo (metros).")]
    [SerializeField] private float worldHeight = 0.05f;
    [Tooltip("Deslocamento local do texto em relacao ao objeto.")]
    [SerializeField] private Vector3 offset = Vector3.zero;
    [Tooltip("Virar sempre para a camera. Desligue em placa fixa de parede.")]
    [SerializeField] private bool billboard = true;
    [SerializeField] private bool visibleOnStart = true;

    private TextMeshPro label;
    private Transform view;

    public string Text => text;
    public bool IsVisible => label != null && label.gameObject.activeSelf;

    private void Awake()
    {
        EnsureBuilt();
        label.gameObject.SetActive(visibleOnStart);
    }

    public void SetText(string value)
    {
        text = value ?? "";
        EnsureBuilt();
        label.text = text;
        label.ForceMeshUpdate();
        ResizeToWorldHeight();
    }

    public void SetColor(Color value)
    {
        color = value;
        if (label != null) label.color = value;
    }

    public void SetVisible(bool value)
    {
        EnsureBuilt();
        label.gameObject.SetActive(value);
    }

    public void SetWorldHeight(float value)
    {
        worldHeight = Mathf.Max(0.001f, value);
        ResizeToWorldHeight();
    }

    public void SetOffset(Vector3 value)
    {
        offset = value;
        if (label != null) label.transform.localPosition = value;
    }

    public void SetBillboard(bool value) => billboard = value;

    public void SetVisibleOnStart(bool value) => visibleOnStart = value;

    private void LateUpdate()
    {
        if (!billboard || label == null || !label.gameObject.activeSelf) return;

        if (view == null)
        {
            var cam = LocalPlayer.Camera;
            if (cam == null) return;
            view = cam.transform;
        }

        // O TMP le para o lado -Z: o +Z do texto aponta para tras do leitor.
        label.transform.rotation = Quaternion.LookRotation(label.transform.position - view.position, Vector3.up);
    }

    private void EnsureBuilt()
    {
        if (label != null) return;

        var go = new GameObject("Texto", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        go.transform.localPosition = offset;

        label = go.AddComponent<TextMeshPro>();
        label.font = DialogueFont.Default;
        label.text = text;
        label.fontSize = 44f;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;

        // Largura folgada: o texto cresce para os lados em vez de quebrar linha.
        label.rectTransform.sizeDelta = new Vector2(24f, 2f);
        label.ForceMeshUpdate();

        ResizeToWorldHeight();
    }

    private void ResizeToWorldHeight()
    {
        if (label == null) return;

        label.ForceMeshUpdate();
        float natural = label.bounds.size.y;
        if (natural <= 0.0001f) return;

        label.transform.localScale = Vector3.one * (worldHeight / natural);
    }
}
