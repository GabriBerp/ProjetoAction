using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class CutsceneOverlay : MonoBehaviour
{
    private GameObject panel;
    private TextMeshProUGUI speaker;
    private TextMeshProUGUI dialogue;
    private TextMeshProUGUI hint;
    private TextMeshProUGUI card;
    private GameObject ending;

    public static CutsceneOverlay Create(Transform parent)
    {
        var root = new GameObject("CutsceneOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(parent, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        var overlay = root.AddComponent<CutsceneOverlay>();
        var background = Child("Dialogue", root.transform, new Vector2(.09f, .045f), new Vector2(.91f, .31f));
        var image = background.gameObject.AddComponent<Image>();
        image.color = new Color(.035f, .045f, .06f, .97f);
        image.raycastTarget = false;
        overlay.panel = background.gameObject;
        overlay.speaker = Label("Speaker", background, new Vector2(.045f, .73f), new Vector2(.955f, .94f), 25f, TextAlignmentOptions.MidlineLeft);
        overlay.dialogue = Label("Line", background, new Vector2(.045f, .22f), new Vector2(.955f, .73f), 30f, TextAlignmentOptions.TopLeft);
        overlay.hint = Label("Advance", background, new Vector2(.045f, .04f), new Vector2(.955f, .20f), 18f, TextAlignmentOptions.MidlineRight);
        overlay.hint.color = new Color(.73f, .78f, .85f);
        var ending = Child("Ending", root.transform, Vector2.zero, Vector2.one).gameObject;
        var black = ending.AddComponent<Image>();
        black.color = Color.black;
        black.raycastTarget = false;
        ending.SetActive(false);
        overlay.ending = ending;
        overlay.card = Label("Card", root.transform, new Vector2(.1f, .22f), new Vector2(.9f, .78f), 45f, TextAlignmentOptions.Center);
        overlay.card.outlineWidth = .25f;
        overlay.HideLine();
        overlay.card.gameObject.SetActive(false);
        return overlay;
    }

    public void ShowLine(string name, Color color, string line)
    {
        speaker.text = name;
        speaker.color = color;
        dialogue.text = line;
        dialogue.maxVisibleCharacters = 0;
        hint.text = "Z / Enter  ·  Mostrar fala";
        panel.SetActive(true);
    }

    public void Reveal(int count, bool complete)
    {
        dialogue.maxVisibleCharacters = count;
        if (complete) hint.text = "Z / Enter  ·  Continuar";
    }

    public void HideLine() => panel.SetActive(false);

    public void ShowEnding() => ending.SetActive(true);

    public void SetCard(string text, float opacity)
    {
        card.text = text;
        card.alpha = opacity;
        card.gameObject.SetActive(opacity > 0f);
    }

    private static TextMeshProUGUI Label(string name, Transform parent, Vector2 min, Vector2 max,
        float size, TextAlignmentOptions alignment)
    {
        var rect = Child(name, parent, min, max);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = DialogueFont.Default;
        text.fontSize = size;
        text.enableAutoSizing = true;
        text.fontSizeMin = size * .65f;
        text.fontSizeMax = size;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.color = Color.white;
        return text;
    }

    private static RectTransform Child(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }
}
