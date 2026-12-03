using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

// Helpers dos elementos 3D da interface. Eles nascem como filhos dos anchors do Canvas
// (Screen Space - Camera), então a escala usada aqui é a mesma do Canvas: 800 x 513 unidades.
public static class DioramaUI
{
    public static Material Solid(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Standard");

        var material = new Material(shader);
        material.name = "DioramaUI";
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        return material;
    }

    public static Renderer Part(Transform parent, PrimitiveType type, string name, Vector3 position,
        Vector3 scale, Material material, Quaternion? rotation = null)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.layer = parent.gameObject.layer;

        var collider = part.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
            Object.Destroy(collider);
        }

        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        if (rotation.HasValue) part.transform.localRotation = rotation.Value;

        var renderer = part.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    // Destrói tudo que veio montado na cena (os cubos placeholder) e o conteúdo antigo.
    public static void Clear(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--)
            Object.Destroy(root.GetChild(i).gameObject);
    }

    public static TextMeshProUGUI Label(Transform parent, string name, Vector3 position, Vector2 size,
        float fontSize, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);

        var text = go.AddComponent<TextMeshProUGUI>();
        text.font = DialogueFont.Default;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.color = Color.white;
        text.text = "";

        var rect = text.rectTransform;
        rect.sizeDelta = size;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition3D = position;
        return text;
    }
}
