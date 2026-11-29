using UnityEngine;

// Moveis e objetos do esconderijo (estatueta, radio, painel).
// Arquivo separado do construtor para nenhum arquivo passar de 300 linhas.
public static class HideoutProps
{
    public struct Prop
    {
        public GameObject Root;
        public DiegeticInteractable Interactable;
        public DiegeticLabel Display;
        public Light Indicator;
    }

    private static readonly Color PlaqueColor = new Color(1f, 0.87f, 0.55f);

    public static Prop Statue(Transform bench, Material iron, Material woodOld)
    {
        var root = new GameObject("Estatueta");
        root.transform.SetParent(bench, false);
        root.transform.localPosition = new Vector3(-0.78f, 0f, 0.02f);

        Box(root.transform, "Pedestal", new Vector3(0f, 0.025f, 0f), new Vector3(0.12f, 0.05f, 0.12f), woodOld);

        var body = Primitive(root.transform, "Corpo", PrimitiveType.Capsule,
            new Vector3(0f, 0.095f, 0.005f), new Vector3(0.042f, 0.05f, 0.042f), iron);
        body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        Primitive(root.transform, "Cabeca", PrimitiveType.Sphere, new Vector3(0f, 0.128f, 0.058f),
            new Vector3(0.05f, 0.048f, 0.05f), iron);
        Primitive(root.transform, "Orelha_E", PrimitiveType.Sphere, new Vector3(-0.022f, 0.152f, 0.052f),
            new Vector3(0.026f, 0.026f, 0.02f), iron);
        Primitive(root.transform, "Orelha_D", PrimitiveType.Sphere, new Vector3(0.022f, 0.152f, 0.052f),
            new Vector3(0.026f, 0.026f, 0.02f), iron);

        var tail = Primitive(root.transform, "Cauda", PrimitiveType.Cylinder, new Vector3(0f, 0.10f, -0.06f),
            new Vector3(0.006f, 0.03f, 0.006f), iron);
        tail.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        Collider(root, new Vector3(0f, 0.09f, 0f), new Vector3(0.16f, 0.19f, 0.20f));

        var plaque = Label(root.transform, "PlacaNome", "PARTIDA", new Vector3(0f, 0.34f, 0f), 0.030f, PlaqueColor, true);

        var interactable = Interactable(root, "Comecar a partida", new Vector3(0f, 0.21f, 0f), 0.038f);

        return new Prop { Root = root, Interactable = interactable, Display = plaque };
    }

    public static Prop Radio(Transform bench, Material iron, Material darkIron, Material rust, Material glass)
    {
        var root = new GameObject("Radio");
        root.transform.SetParent(bench, false);
        root.transform.localPosition = new Vector3(0f, 0f, 0.02f);

        Box(root.transform, "Gabinete", new Vector3(0f, 0.085f, 0f), new Vector3(0.30f, 0.17f, 0.15f), iron);
        Box(root.transform, "Painel", new Vector3(0f, 0.095f, -0.078f), new Vector3(0.28f, 0.11f, 0.012f), darkIron);
        Box(root.transform, "Visor", new Vector3(0f, 0.132f, -0.086f), new Vector3(0.15f, 0.04f, 0.006f), glass);
        Box(root.transform, "Grade", new Vector3(0.07f, 0.075f, -0.084f), new Vector3(0.11f, 0.05f, 0.004f), rust);

        for (int i = 0; i < 2; i++)
        {
            var knob = Primitive(root.transform, $"Botao_{i}", PrimitiveType.Cylinder,
                new Vector3(-0.10f + i * 0.075f, 0.068f, -0.088f), new Vector3(0.022f, 0.011f, 0.022f), darkIron);
            knob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        var crank = Primitive(root.transform, "Manivela", PrimitiveType.Cylinder,
            new Vector3(0.16f, 0.09f, 0f), new Vector3(0.008f, 0.035f, 0.008f), rust);
        crank.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        Collider(root, new Vector3(0f, 0.085f, 0f), new Vector3(0.33f, 0.19f, 0.18f));

        Label(root.transform, "PlacaNome", "HOSPEDAR", new Vector3(0f, 0.34f, 0f), 0.030f, PlaqueColor, true);
        var display = Label(root.transform, "Recado", "", new Vector3(0f, 0.27f, 0f), 0.024f,
            new Color(1f, 0.55f, 0.35f), false);

        var indicator = Point(root.transform, "LuzSinal", new Vector3(0.13f, 0.16f, -0.06f),
            new Color(1f, 0.35f, 0.25f), 0.7f, 0.45f);

        var interactable = Interactable(root, "Girar a manivela", new Vector3(0f, 0.20f, 0f), 0.036f);

        return new Prop { Root = root, Interactable = interactable, Display = display, Indicator = indicator };
    }

    public static Prop Panel(Transform bench, Material darkIron, Material iron, Material rust, Material glass)
    {
        var root = new GameObject("Painel");
        root.transform.SetParent(bench, false);
        root.transform.localPosition = new Vector3(0.78f, 0f, 0.02f);

        Box(root.transform, "Gabinete", new Vector3(0f, 0.095f, 0f), new Vector3(0.28f, 0.19f, 0.11f), darkIron);
        Box(root.transform, "Chapa", new Vector3(0f, 0.10f, -0.058f), new Vector3(0.24f, 0.10f, 0.012f), iron);
        Box(root.transform, "Visor", new Vector3(0f, 0.166f, -0.056f), new Vector3(0.20f, 0.045f, 0.008f), glass);

        for (int i = 0; i < 4; i++)
        {
            var dial = Primitive(root.transform, $"Tambor_{i + 1}", PrimitiveType.Cylinder,
                new Vector3(-0.075f + i * 0.05f, 0.09f, -0.068f), new Vector3(0.024f, 0.011f, 0.024f), rust);
            dial.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        Collider(root, new Vector3(0f, 0.095f, 0f), new Vector3(0.31f, 0.21f, 0.14f));

        Label(root.transform, "PlacaNome", "ENTRAR", new Vector3(0f, 0.34f, 0f), 0.030f, PlaqueColor, true);
        var display = Label(root.transform, "Recado", "", new Vector3(0f, 0.27f, 0f), 0.024f,
            new Color(1f, 0.55f, 0.35f), false);

        var indicator = Point(root.transform, "LuzSinal", new Vector3(-0.13f, 0.17f, -0.07f),
            new Color(1f, 0.35f, 0.25f), 0.7f, 0.45f);

        var interactable = Interactable(root, "Discar um endereco", new Vector3(0f, 0.20f, 0f), 0.036f);

        return new Prop { Root = root, Interactable = interactable, Display = display, Indicator = indicator };
    }

    // ---------- blocos reaproveitados ----------

    public static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material,
        bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = size;

        if (material != null) go.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!keepCollider) StripCollider(go);

        return go;
    }

    public static Light Point(Transform parent, string name, Vector3 position, Color color, float range,
        float intensity)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;

        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = intensity;

        // As luzes de sinal ficam na frente do corpo; sem sombra elas nao somem atras dele.
        light.shadows = LightShadows.None;
        return light;
    }

    public static GameObject Primitive(Transform parent, string name, PrimitiveType type, Vector3 position,
        Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;

        if (material != null) go.GetComponent<MeshRenderer>().sharedMaterial = material;
        StripCollider(go);

        return go;
    }

    private static DiegeticLabel Label(Transform parent, string name, string text, Vector3 offset, float height,
        Color color, bool visible)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var label = go.AddComponent<DiegeticLabel>();
        label.SetOffset(offset);
        label.SetWorldHeight(height);
        label.SetColor(color);
        label.SetText(text);
        label.SetVisibleOnStart(visible);
        label.SetVisible(visible);

        return label;
    }

    private static DiegeticInteractable Interactable(GameObject root, string idleLabel, Vector3 promptOffset,
        float promptHeight)
    {
        var interactable = root.AddComponent<DiegeticInteractable>();
        interactable.SetLabels(idleLabel, "Indisponivel");
        interactable.SetPrompt(promptOffset, promptHeight);
        return interactable;
    }

    private static void Collider(GameObject root, Vector3 center, Vector3 size)
    {
        var box = root.AddComponent<BoxCollider>();
        box.center = center;
        box.size = size;
    }

    private static void StripCollider(GameObject go)
    {
        var collider = go.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
    }
}
