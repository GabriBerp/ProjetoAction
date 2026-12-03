using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Peças reaproveitadas pelo construtor: caixas, cilindros, textos 3D e o rato em pose de vitrine.
// Nada aqui cria collider: só os botões podem ser atingidos pela mira do mouse.
public static class HideoutGeometry
{
    public const string RatPath = "Assets/Models/Rat.fbx";
    public const string RatAnimatorPath = "Assets/Animations/RatAnimator.controller";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    private static readonly Dictionary<string, Material> Cache = new();

    public static Material Mat(string path)
    {
        if (Cache.TryGetValue(path, out var cached)) return cached;

        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        Cache[path] = material;
        return material;
    }

    public static GameObject Node(string name, Transform parent, Vector3 position)
    {
        return Node(name, parent, position, Quaternion.identity);
    }

    public static GameObject Node(string name, Transform parent, Vector3 position, Quaternion rotation)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = rotation;
        return go;
    }

    public static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material)
    {
        return Box(name, parent, center, size, material, Quaternion.identity);
    }

    public static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material,
        Quaternion rotation)
    {
        var go = Solid(name, parent, "Cube.fbx", material);
        go.transform.localPosition = center;
        go.transform.localRotation = rotation;
        go.transform.localScale = size;
        return go;
    }

    // Cilindro olhando para +Y, com diâmetro e altura em metros.
    public static GameObject Cylinder(string name, Transform parent, Vector3 center, float diameter, float height,
        Material material)
    {
        return Cylinder(name, parent, center, diameter, height, material, Quaternion.identity);
    }

    public static GameObject Cylinder(string name, Transform parent, Vector3 center, float diameter, float height,
        Material material, Quaternion rotation)
    {
        var go = Solid(name, parent, "Cylinder.fbx", material);
        go.transform.localPosition = center;
        go.transform.localRotation = rotation;
        go.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
        return go;
    }

    public static GameObject Sphere(string name, Transform parent, Vector3 center, float diameter, Material material)
    {
        var go = Solid(name, parent, "Sphere.fbx", material);
        go.transform.localPosition = center;
        go.transform.localScale = Vector3.one * diameter;
        return go;
    }

    private static GameObject Solid(string name, Transform parent, string meshName, Material material)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);

        go.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>(meshName);

        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        return go;
    }

    public static GameObject Rat(string name, Transform parent, Vector3 position, Quaternion rotation, Material skin,
        float targetHeight)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RatPath);
        var rat = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        rat.name = name;
        rat.transform.localPosition = position;
        rat.transform.localRotation = rotation;
        rat.transform.localScale = Vector3.one;

        // O modelo do rato não traz Animator: sem ele, o rato fica na pose deitada do bind pose.
        var animator = rat.GetComponentInChildren<Animator>(true);
        if (animator == null) animator = rat.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(RatAnimatorPath);
        animator.applyRootMotion = false;

        foreach (var renderer in rat.GetComponentsInChildren<Renderer>(true))
        {
            if (skin != null) renderer.sharedMaterial = skin;
            renderer.shadowCastingMode = ShadowCastingMode.On;
        }

        var statue = rat.AddComponent<RatStatue>();
        statue.Init(targetHeight);
        return rat;
    }

    // Texto 3D com a altura pedida em metros. A medida é feita antes de girar o texto,
    // senão a caixa girada encolhe a altura calculada.
    public static TextMeshPro Text(string name, Transform parent, string content, Vector3 position, Quaternion rotation,
        float height, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        var text = go.AddComponent<TextMeshPro>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        text.text = content;
        text.fontSize = 48f;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.rectTransform.sizeDelta = new Vector2(20f, 2f);
        text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        text.ForceMeshUpdate();

        float natural = text.bounds.size.y;
        if (natural > 0.0001f) go.transform.localScale = Vector3.one * (height / natural);

        go.transform.localPosition = position;
        go.transform.localRotation = rotation;
        return text;
    }

    // Plaquinha de madeira com o texto na frente, virada para quem está olhando.
    // Devolve a placa (não o texto) para o contorno branco conseguir copiá-la.
    public static GameObject Sign(string name, Transform parent, string content, Vector3 position, Vector3 viewer,
        Vector2 plaqueSize, float textHeight, Material plaqueMaterial, Color textColor)
    {
        Vector3 face = (position - viewer).normalized;
        Quaternion rotation = Quaternion.LookRotation(face, Vector3.up);
        Vector3 plaqueCenter = position + face * 0.008f;

        var plaque = Box(name + "_Placa", parent, plaqueCenter, new Vector3(plaqueSize.x, plaqueSize.y, 0.012f),
            plaqueMaterial, rotation);

        Text(name + "_Texto", parent, content, plaqueCenter - face * 0.011f, rotation, textHeight, textColor);
        return plaque;
    }

    // Cópia invisível da placa, ativada no hover. O MenuOutline cuida da cor e do tamanho.
    public static MenuOutline PlaqueOutline(string name, Transform parent, GameObject plaque, Material material)
    {
        var container = Node(name, parent, plaque.transform.position, plaque.transform.rotation);
        Box(name + "_Casca", container.transform, Vector3.zero, plaque.transform.localScale, material);
        var outline = container.AddComponent<MenuOutline>();
        container.SetActive(false);
        return outline;
    }
}
