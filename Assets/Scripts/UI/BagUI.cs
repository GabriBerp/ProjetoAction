using UnityEngine;

// O bolso mantém a mesma forma cheio ou vazio. O primeiro encaixe é o topo da pilha.
public class BagUI : MonoBehaviour
{
    [Header("Layout (unidades do Canvas)")]
    [Tooltip("Centro do slot do item que sai primeiro.")]
    [SerializeField] private Vector3 firstSlot = new Vector3(-330f, 108f, 70f);
    [SerializeField] private Vector2 slotSize = new Vector2(46f, 34f);

    private Backpack bag;
    private Transform content;
    private TMPro.TextMeshProUGUI status;
    private TMPro.TextMeshProUGUI[] itemLabels;
    private Canvas sourceCanvas;
    private Canvas textCanvas;
    private readonly System.Collections.Generic.List<PocketText> labels = new();

    private struct PocketText
    {
        public TMPro.TextMeshProUGUI text;
        public Vector3 position;
        public Vector2 size;
        public float fontSize;
    }

    private const int Columns = 5;
    private const float Gap = 4f;
    private Material nextMaterial;
    private Material frameMaterial;
    private Material leatherMaterial;
    private Material slotMaterial;
    private Material meleeMaterial;
    private Material gunMaterial;
    private Material consumableMaterial;
    private Material otherMaterial;

    private void Start()
    {
        var hand = FindAnyObjectByType<PlayerHand>();
        if (hand != null) bag = hand.Bag;

        DioramaUI.Clear(transform);
        sourceCanvas = GetComponentInParent<Canvas>();
        var textRoot = new GameObject("Texto da bolsa", typeof(RectTransform), typeof(Canvas));
        textCanvas = textRoot.GetComponent<Canvas>();
        textCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        textCanvas.sortingOrder = 20;

        content = new GameObject("Conteudo").transform;
        content.gameObject.layer = gameObject.layer;
        content.SetParent(transform, false);

        frameMaterial = DioramaUI.Solid(new Color(.51f, .32f, .15f));
        leatherMaterial = DioramaUI.Solid(new Color(.32f, .18f, .095f));
        nextMaterial = DioramaUI.Solid(new Color(.96f, .68f, .29f));
        slotMaterial = DioramaUI.Solid(new Color(.17f, .10f, .07f));
        BuildPocket();

        meleeMaterial = DioramaUI.Solid(new Color(0.82f, 0.82f, 0.86f));
        gunMaterial = DioramaUI.Solid(new Color(0.32f, 0.34f, 0.38f));
        consumableMaterial = DioramaUI.Solid(new Color(0.42f, 0.72f, 0.38f));
        otherMaterial = DioramaUI.Solid(new Color(0.85f, 0.78f, 0.58f));

        if (bag != null) bag.Changed += Rebuild;
        Rebuild();
    }

    private void OnDestroy()
    {
        if (bag != null) bag.Changed -= Rebuild;
        if (textCanvas != null) Destroy(textCanvas.gameObject);
    }

    private int Capacity => bag != null ? bag.Capacity : 0;
    private float PitchX => slotSize.x + Gap;
    private float PitchY => slotSize.y + Gap;

    private Vector3 SlotPosition(int index) =>
        firstSlot + new Vector3(index % Columns * PitchX, -(index / Columns) * PitchY, 0f);

    private void BuildPocket()
    {
        int columns = Mathf.Clamp(Capacity, 1, Columns);
        int rows = Mathf.Max(1, Mathf.CeilToInt(Capacity / (float)Columns));
        float width = (columns - 1) * PitchX + slotSize.x + 16f;
        float height = (rows - 1) * PitchY + slotSize.y + 34f;
        Vector3 center = firstSlot + new Vector3((columns - 1) * PitchX * .5f, 8f - (rows - 1) * PitchY * .5f, 3f);
        DioramaUI.Part(transform, PrimitiveType.Cube, "Couro da bolsa", center,
            new Vector3(width, height, 3f), leatherMaterial);
        var rim = center + new Vector3(0f, height * .5f - 3f, -1.5f);
        DioramaUI.Part(transform, PrimitiveType.Cube, "Borda costurada", rim,
            new Vector3(width - 5f, 4f, 1.5f), frameMaterial);
        Vector3 heading = firstSlot + new Vector3((columns - 1) * PitchX * .5f, slotSize.y * .5f + 10f, -4f);
        status = PocketLabel("EstadoBolsa", heading, new Vector2(width - 12f, 17f), 12f);
        status.color = new Color(1f, .88f, .64f);

        itemLabels = new TMPro.TextMeshProUGUI[Capacity];
        for (int index = 0; index < Capacity; index++)
        {
            Vector3 position = SlotPosition(index);
            DioramaUI.Part(transform, PrimitiveType.Cube, "Costura do encaixe", position + Vector3.forward,
                new Vector3(slotSize.x, slotSize.y, 1f), frameMaterial);
            DioramaUI.Part(transform, PrimitiveType.Cube, "Encaixe " + (index + 1), position,
                new Vector3(slotSize.x - 2f, slotSize.y - 2f, 1f), slotMaterial);
            itemLabels[index] = PocketLabel("Nome " + (index + 1),
                position + new Vector3(0f, -11f, 0f), new Vector2(slotSize.x - 4f, 11f), 8f);
        }
    }

    private void Rebuild()
    {
        if (content == null) return;
        foreach (var label in itemLabels) label.text = "";
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            GameObject old = content.GetChild(i).gameObject;
            old.SetActive(false);
            Destroy(old);
        }

        int index = 0;
        if (bag != null)
        {
            foreach (var item in bag.Items)
            {
                if (!(item is Component component) || component == null) continue;
                if (index >= Capacity) break;
                BuildSlot(index++, component);
            }
        }
        status.text = $"Bolsa   {index}/{Capacity}";
    }

    private void BuildSlot(int index, Component item)
    {
        var root = new GameObject("Slot" + (index + 1)).transform;
        root.gameObject.layer = gameObject.layer;
        root.SetParent(content, false);
        root.localPosition = SlotPosition(index);
        BuildIcon(root, item);

        if (index == 0)
            DioramaUI.Part(root, PrimitiveType.Cube, "Próximo item", new Vector3(0f, slotSize.y * .5f - 1f, -2f),
                new Vector3(slotSize.x - 3f, 2f, 1f), nextMaterial);

        itemLabels[index].text = item.name.Split('_')[0];
    }

    private TMPro.TextMeshProUGUI PocketLabel(string objectName,
        Vector3 position, Vector2 size, float fontSize)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(textCanvas.transform, false);
        var label = go.AddComponent<TMPro.TextMeshProUGUI>();
        label.font = DialogueFont.Default;
        label.color = new Color(1f, .94f, .8f);
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        label.overflowMode = TMPro.TextOverflowModes.Ellipsis;
        label.raycastTarget = false;
        labels.Add(new PocketText { text = label, position = position, size = size, fontSize = fontSize });
        return label;
    }

    private void LateUpdate()
    {
        if (textCanvas == null) return;
        var camera = sourceCanvas != null ? sourceCanvas.worldCamera : null;
        textCanvas.enabled = camera != null && sourceCanvas.isActiveAndEnabled;
        if (!textCanvas.enabled) return;

        foreach (var entry in labels)
        {
            Vector2 center = camera.WorldToScreenPoint(transform.TransformPoint(entry.position));
            Vector2 edge = camera.WorldToScreenPoint(transform.TransformPoint(entry.position + (Vector3)entry.size));
            var rect = entry.text.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.anchoredPosition = center;
            rect.sizeDelta = new Vector2(Mathf.Abs(edge.x - center.x), Mathf.Abs(edge.y - center.y));
            entry.text.fontSize = entry.fontSize * rect.sizeDelta.x / entry.size.x;
        }
    }

    private void BuildIcon(Transform root, Component item)
    {
        var melee = item.GetComponent<SwingWeapon>();
        if (melee != null)
        {
            DioramaUI.Part(root, PrimitiveType.Cube, "Lamina", new Vector3(1.5f, 2f, -3.2f),
                new Vector3(3.5f, 17f, 3f), meleeMaterial, Quaternion.Euler(0f, 0f, 24f));
            DioramaUI.Part(root, PrimitiveType.Capsule, "Cabo", new Vector3(-4f, -6f, -3.2f),
                new Vector3(2.6f, 7f, 2.6f), meleeMaterial, Quaternion.Euler(0f, 0f, 24f));
            return;
        }

        if (item.GetComponent<Gun>() != null)
        {
            DioramaUI.Part(root, PrimitiveType.Cube, "Cano", new Vector3(0f, 2.5f, -3.2f),
                new Vector3(18f, 4.5f, 3.5f), gunMaterial);
            DioramaUI.Part(root, PrimitiveType.Cube, "Cabo", new Vector3(4.5f, -5f, -3.2f),
                new Vector3(4f, 9f, 3.5f), gunMaterial, Quaternion.Euler(0f, 0f, -12f));
            return;
        }

        if (item.GetComponent<Consumable>() != null)
        {
            DioramaUI.Part(root, PrimitiveType.Sphere, "Consumivel", new Vector3(0f, 0f, -3.2f),
                new Vector3(11f, 11f, 5f), consumableMaterial);
            return;
        }

        DioramaUI.Part(root, PrimitiveType.Cube, "Item", new Vector3(0f, 0f, -3.2f),
            new Vector3(12f, 12f, 4f), otherMaterial);
    }
}

