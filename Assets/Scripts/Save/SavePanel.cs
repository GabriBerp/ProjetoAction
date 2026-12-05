using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// A única parte não-diegética do save: a lista dos 5 últimos registros.
// Abre pelo [Tab] na estação da mesa; clique num registro para voltar a ele (perde o
// progresso posterior). O ato de salvar continua sendo o caderno no mundo.
public class SavePanel : MonoBehaviour
{
    private const float PanelWidth = 820f;
    private const float PanelHeight = 560f;

    private static readonly Color PanelColor = new Color(0.055f, 0.05f, 0.045f, 0.95f);
    private static readonly Color RowIdle = new Color(0.115f, 0.10f, 0.085f, 1f);
    private static readonly Color RowHover = new Color(0.22f, 0.18f, 0.13f, 1f);
    private static readonly Color RowEmpty = new Color(0.09f, 0.085f, 0.075f, 1f);
    private static readonly Color TextColor = new Color(0.93f, 0.88f, 0.75f);
    private static readonly Color MutedColor = new Color(0.60f, 0.56f, 0.48f);

    private static SavePanel instance;

    private readonly List<RectTransform> rows = new List<RectTransform>();
    private readonly List<Image> rowBackgrounds = new List<Image>();
    private readonly List<TextMeshProUGUI> rowTitles = new List<TextMeshProUGUI>();
    private readonly List<TextMeshProUGUI> rowDetails = new List<TextMeshProUGUI>();

    private GameObject root;
    private PlayerLook look;
    private PlayerHand hand;
    private CharacterMotor motor;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    public static bool IsOpen => instance != null && instance.root != null && instance.root.activeSelf;

    public static void OpenPanel()
    {
        if (IsOpen) return;

        // O painel não vive em DontDestroyOnLoad: um reload de cena (morte com o painel aberto)
        // pode deixar a instância com o canvas já destruído. Nesse caso ele é remontado inteiro.
        if (instance == null || instance.root == null)
        {
            if (instance != null) Destroy(instance.gameObject);

            var go = new GameObject("SavePanel");
            instance = go.AddComponent<SavePanel>();
            instance.Build();
        }

        instance.Show();
    }

    private void Build()
    {
        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        root = canvasGo;

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;   // abaixo do ScreenFader (999)

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var panel = NewRect("Painel", canvasGo.transform);
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(PanelWidth, PanelHeight);
        panel.anchoredPosition = Vector2.zero;

        var background = panel.gameObject.AddComponent<Image>();
        background.color = PanelColor;
        background.raycastTarget = false;

        var title = NewText("Titulo", panel, "REGISTROS DA TOCA", 30f, TextColor, TextAlignmentOptions.Center);
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.pivot = new Vector2(0.5f, 1f);
        title.rectTransform.offsetMin = new Vector2(24f, -76f);
        title.rectTransform.offsetMax = new Vector2(-24f, -24f);

        var subtitle = NewText("Subtitulo", panel,
            "Os 5 registros mais recentes — clique num deles para voltar a esse momento",
            17f, MutedColor, TextAlignmentOptions.Center);
        subtitle.rectTransform.anchorMin = new Vector2(0f, 1f);
        subtitle.rectTransform.anchorMax = new Vector2(1f, 1f);
        subtitle.rectTransform.pivot = new Vector2(0.5f, 1f);
        subtitle.rectTransform.offsetMin = new Vector2(24f, -112f);
        subtitle.rectTransform.offsetMax = new Vector2(-24f, -78f);

        for (int i = 0; i < SaveSystem.MaxSlots; i++)
        {
            var row = NewRect("Registro" + i, panel);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.offsetMin = new Vector2(36f, 0f);
            row.offsetMax = new Vector2(-36f, 0f);
            row.sizeDelta = new Vector2(-72f, 66f);
            row.anchoredPosition = new Vector2(0f, -132f - i * 74f);

            var image = row.gameObject.AddComponent<Image>();
            image.color = RowIdle;
            image.raycastTarget = false;

            var rowTitle = NewText("Titulo", row, "", 21f, TextColor, TextAlignmentOptions.MidlineLeft);
            rowTitle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            rowTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            rowTitle.rectTransform.offsetMin = new Vector2(20f, 0f);
            rowTitle.rectTransform.offsetMax = new Vector2(-20f, -6f);

            var rowDetail = NewText("Detalhe", row, "", 16f, MutedColor, TextAlignmentOptions.MidlineLeft);
            rowDetail.rectTransform.anchorMin = new Vector2(0f, 0f);
            rowDetail.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            rowDetail.rectTransform.offsetMin = new Vector2(20f, 4f);
            rowDetail.rectTransform.offsetMax = new Vector2(-20f, 0f);

            rows.Add(row);
            rowBackgrounds.Add(image);
            rowTitles.Add(rowTitle);
            rowDetails.Add(rowDetail);
        }

        var footer = NewText("Rodape", panel,
            "[ESC] fecha  ·  voltar a um registro perde todo o progresso feito depois dele",
            16f, MutedColor, TextAlignmentOptions.Center);
        footer.rectTransform.anchorMin = new Vector2(0f, 0f);
        footer.rectTransform.anchorMax = new Vector2(1f, 0f);
        footer.rectTransform.pivot = new Vector2(0.5f, 0f);
        footer.rectTransform.offsetMin = new Vector2(24f, 18f);
        footer.rectTransform.offsetMax = new Vector2(-24f, 54f);

        root.SetActive(false);
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static TextMeshProUGUI NewText(string name, Transform parent, string content,
        float size, Color color, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var text = go.AddComponent<TextMeshProUGUI>();
        text.font = DialogueFont.Default;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;

        return text;
    }

    private void Show()
    {
        look = FindAnyObjectByType<PlayerLook>();
        hand = FindAnyObjectByType<PlayerHand>();
        motor = FindAnyObjectByType<CharacterMotor>();

        Refresh();

        root.SetActive(true);
        FeedbackBus.Raise(FeedbackCue.PanelOpen, Vector3.zero);

        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (look != null) look.enabled = false;
        if (hand != null) hand.enabled = false;
        if (motor != null) motor.Locked = true;
    }

    private void Close()
    {
        if (root != null) root.SetActive(false);
        FeedbackBus.Raise(FeedbackCue.PanelClose, Vector3.zero);

        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;

        if (look != null) look.enabled = true;
        if (hand != null) hand.enabled = true;
        if (motor != null) motor.Locked = false;
    }

    private void Refresh()
    {
        int count = SaveSystem.Count;

        for (int i = 0; i < rows.Count; i++)
        {
            // Um save gravado sem jogador (ou um registro antigo sem o bloco) aparece como vazio
            // em vez de derrubar o painel com NullReference.
            bool filled = i < count && SaveSystem.SlotAt(i) != null;
            var slot = filled ? SaveSystem.SlotAt(i) : null;

            rowTitles[i].text = filled
                ? $"{i + 1}.  {slot.label}"
                : $"{i + 1}.  — vazio —";

            int health = filled && slot.player != null ? slot.player.health : 0;
            rowDetails[i].text = filled
                ? $"{slot.savedAt}   ·   {slot.KindLabel}   ·   vida {health}"
                : "";

            rowBackgrounds[i].color = filled ? RowIdle : RowEmpty;
            rowTitles[i].color = filled ? TextColor : MutedColor;
            rowBackgrounds[i].enabled = true;
        }
    }

    private void Update()
    {
        if (!IsOpen) return;

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard[Key.Escape].wasPressedThisFrame)
        {
            Close();
            return;
        }

        var mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 pointer = mouse.position.ReadValue();
        int count = SaveSystem.Count;

        for (int i = 0; i < rows.Count; i++)
        {
            bool hover = i < count && RectTransformUtility.RectangleContainsScreenPoint(rows[i], pointer);

            rowBackgrounds[i].color = hover ? RowHover : (i < count ? RowIdle : RowEmpty);

            if (hover && mouse.leftButton.wasPressedThisFrame)
            {
                LoadSlot(i);
                return;
            }
        }
    }

    private void LoadSlot(int index)
    {
        if (!IsOpen || SaveSystem.SlotAt(index) == null) return;
        Close();
        SaveLoader.Load(index);
    }
}
