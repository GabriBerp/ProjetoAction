using System.Collections.Generic;
using UnityEngine;

// Contador de ratinhos: cada ratinho vale 10 de vida. Enquanto está cheio ele é branco;
// a cada 10 de vida perdidos um ratinho (da direita para a esquerda) fica todo preto.
public class HealthUI : MonoBehaviour
{
    [Header("Layout (unidades do Canvas)")]
    [SerializeField] private Vector3 origin = new Vector3(-360f, 152f, 44.6f);
    [Tooltip("Largura de um ratinho, em unidades do Canvas.")]
    [SerializeField] private float ratSize = 12f;
    [SerializeField] private float spacing = 19f;
    [SerializeField] private int columns = 12;
    [SerializeField] private float rowSpacing = 24f;

    [Header("Vida")]
    [SerializeField] private int hitPointsPerRat = 10;
    [SerializeField] private int maxRats = 30;

    private readonly List<Renderer[]> rats = new List<Renderer[]>();
    private Health health;
    private Material white;
    private Material black;
    private int builtForMax = -1;

    private void Start()
    {
        ((RectTransform)transform).anchoredPosition = Vector2.zero;
        var hand = FindAnyObjectByType<PlayerHand>();
        if (hand != null) health = hand.GetComponent<Health>();
        if (health == null) health = FindAnyObjectByType<Health>();

        white = DioramaUI.Solid(new Color(1f, .79f, .42f));
        black = DioramaUI.Solid(new Color(.30f, .22f, .19f));

        DioramaUI.Clear(transform);
        Build(health != null ? health.Max : 120);

        if (health == null) return;
        health.HealthChanged += Refresh;
        Refresh(health.Current, health.Max);
    }

    private void OnDestroy()
    {
        if (health != null) health.HealthChanged -= Refresh;
    }

    private void Build(int maxHealth)
    {
        int count = Mathf.Clamp(Mathf.CeilToInt(maxHealth / (float)Mathf.Max(1, hitPointsPerRat)), 1, maxRats);
        builtForMax = maxHealth;

        DioramaUI.Clear(transform);
        rats.Clear();

        int across = Mathf.Min(count, Mathf.Max(1, columns));
        int rows = Mathf.CeilToInt(count / (float)across);
        Vector3 center = origin + new Vector3((across-1)*spacing*.5f, -(rows-1)*rowSpacing*.5f, ratSize);
        DioramaUI.Part(transform, PrimitiveType.Cube, "Madeira", center,
            new Vector3((across-1)*spacing+ratSize*2.3f, (rows-1)*rowSpacing+ratSize*1.65f, 2f), DioramaUI.Solid(new Color(.17f,.10f,.07f)));
        for (int i = 0; i < count; i++)
        {
            int column = i % Mathf.Max(1, columns);
            int line = i / Mathf.Max(1, columns);

            var root = new GameObject("Ratinho" + (i + 1)).transform;
            root.SetParent(transform, false);
            root.localPosition = origin + new Vector3(column * spacing, -line * rowSpacing, 0f);

            rats.Add(BuildRat(root, ratSize));
        }
    }

    private Renderer[] BuildRat(Transform root, float s)
    {
        var parts = new List<Renderer>
        {
            // Corpo alongado (perfil), cabeça, orelhas, focinho e rabo.
            DioramaUI.Part(root, PrimitiveType.Sphere, "Corpo", Vector3.zero,
                new Vector3(0.95f * s, 0.52f * s, 0.55f * s), white),
            DioramaUI.Part(root, PrimitiveType.Sphere, "Cabeca", new Vector3(0.50f * s, 0.16f * s, 0f),
                new Vector3(0.44f * s, 0.40f * s, 0.40f * s), white),
            DioramaUI.Part(root, PrimitiveType.Sphere, "OrelhaFrente", new Vector3(0.52f * s, 0.37f * s, 0.09f * s),
                new Vector3(0.16f * s, 0.20f * s, 0.06f * s), white),
            DioramaUI.Part(root, PrimitiveType.Sphere, "OrelhaTras", new Vector3(0.52f * s, 0.37f * s, -0.09f * s),
                new Vector3(0.16f * s, 0.20f * s, 0.06f * s), white),
            DioramaUI.Part(root, PrimitiveType.Sphere, "Focinho", new Vector3(0.80f * s, 0.12f * s, 0f),
                new Vector3(0.16f * s, 0.12f * s, 0.13f * s), white),
            DioramaUI.Part(root, PrimitiveType.Capsule, "Rabo", new Vector3(-0.60f * s, 0.04f * s, 0f),
                new Vector3(0.05f * s, 0.26f * s, 0.05f * s), white, Quaternion.Euler(0f, 0f, 75f))
        };

        return parts.ToArray();
    }

    private void Refresh(int current, int max)
    {
        if (max != builtForMax) Build(max);

        int total = rats.Count;
        if (total == 0) return;

        // Tudo que sobrou cheio fica branco; o resto vira preto, um ratinho por 10 de vida.
        int whiteCount = Mathf.Clamp(Mathf.CeilToInt(current / (float)Mathf.Max(1, hitPointsPerRat)), 0, total);

        for (int i = 0; i < total; i++)
        {
            var material = i < whiteCount ? white : black;
            foreach (var renderer in rats[i])
                if (renderer != null) renderer.sharedMaterial = material;
        }
    }
}
