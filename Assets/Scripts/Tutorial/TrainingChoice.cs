using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TrainingChoice : MonoBehaviour
{
    private static readonly Color Ink = new Color(.12f, .10f, .08f);
    private static readonly Color Paper = new Color(.98f, .91f, .76f);
    private static readonly Color Gold = new Color(.98f, .73f, .34f);
    private readonly Image[] options = new Image[2];
    private Action<bool> respond;

    public static void Show(Transform owner, string title, string detail, string yes, string no,
        Action<bool> respond)
    {
        var go = new GameObject("Escolha de treino", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(owner, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);

        var choice = go.AddComponent<TrainingChoice>();
        choice.respond = respond;
        var dim = Rect(go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Fill(dim, new Color(.04f, .03f, .02f, .67f));
        var panel = Rect(dim, Vector2.one * .5f, Vector2.one * .5f,
            new Vector2(-270, -129), new Vector2(270, 129));
        Fill(panel, Ink);
        Label(panel, title, 34, Paper, new Vector2(24, 177), new Vector2(-24, 237));
        Label(panel, detail, 22, Paper, new Vector2(28, 96), new Vector2(-28, 178));
        choice.AddOption(panel, 0, 22, 272, "[1]  " + yes);
        choice.AddOption(panel, 1, 280, 518, "[2]  " + no);
    }

    private void AddOption(RectTransform panel, int index, float left, float right, string label)
    {
        var rect = Rect(panel, Vector2.zero, Vector2.zero, new Vector2(left, 25), new Vector2(right, 79));
        options[index] = Fill(rect, Paper);
        Label(rect, label, 22, Ink, Vector2.zero, Vector2.zero, Vector2.one);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        for (int i = 0; i < options.Length; i++)
        {
            bool hover = mouse != null &&
                RectTransformUtility.RectangleContainsScreenPoint(options[i].rectTransform, mouse.position.ReadValue());
            options[i].color = hover ? Gold : Paper;
            bool shortcut = keyboard != null && (i == 0
                ? keyboard.digit1Key.wasPressedThisFrame
                : keyboard.digit2Key.wasPressedThisFrame);
            if (!shortcut && !(hover && mouse.leftButton.wasPressedThisFrame)) continue;

            gameObject.SetActive(false);
            respond(i == 0);
            Destroy(gameObject);
            return;
        }
    }

    private static RectTransform Rect(Transform parent, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        var rect = (RectTransform)new GameObject("Área", typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    private static Image Fill(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        image.color = color;
        return image;
    }

    private static void Label(RectTransform parent, string value, float size, Color color,
        Vector2 offsetMin, Vector2 offsetMax, Vector2? anchorMax = null)
    {
        var text = Rect(parent, Vector2.zero, anchorMax ?? Vector2.right, offsetMin, offsetMax)
            .gameObject.AddComponent<TextMeshProUGUI>();
        text.font = DialogueFont.Default;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }
}
