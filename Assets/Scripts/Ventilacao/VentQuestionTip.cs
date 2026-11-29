using TMPro;
using UnityEngine;

// Placa world-space usada pelas portas para dizer por que estao trancadas.
// Constroi o Canvas/TextMeshPro em runtime, entao basta adicionar o componente.
public class VentQuestionTip : MonoBehaviour
{
    [TextArea]
    [SerializeField] private string message = "Trancada";

    [Tooltip("Deslocamento local do texto em relacao a porta.")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.1f, 0f);

    [SerializeField] private float width = 4f;
    [SerializeField] private float height = 1.2f;
    [SerializeField] private float fontSize = 34f;
    [SerializeField] private Color color = new Color(1f, 0.86f, 0.45f);

    private Canvas canvas;
    private TextMeshProUGUI text;
    private bool built;

    public string Message => message;
    public bool IsVisible => canvas != null && canvas.gameObject.activeSelf;

    private void Awake()
    {
        Build();
        Hide();
    }

    public void SetMessage(string value)
    {
        message = value;
        if (text != null) text.text = value;
    }

    public void Show()
    {
        Build();
        if (canvas == null) return;
        canvas.gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (canvas != null) canvas.gameObject.SetActive(false);
    }

    private void Build()
    {
        if (built) return;
        built = true;

        var canvasGo = new GameObject("VentTipCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        canvasGo.transform.localPosition = offset;
        canvasGo.transform.localRotation = Quaternion.identity;

        canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        var canvasRect = canvasGo.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(width * 100f, height * 100f);
        canvasRect.localScale = Vector3.one * 0.01f;

        var textGo = new GameObject("VentTipText", typeof(RectTransform));
        textGo.transform.SetParent(canvasGo.transform, false);

        text = textGo.AddComponent<TextMeshProUGUI>();
        text.text = message;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;

        var textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }
}
