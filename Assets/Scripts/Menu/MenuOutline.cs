using UnityEngine;
using UnityEngine.Rendering;

// Borda branca ao redor do botão. A cópia do modelo é maior que o original e usa
// um material branco sem faces da frente: sobra só a silhueta por fora do objeto.
// A casca nasce desligada na cena e só é montada no primeiro hover.
public class MenuOutline : MonoBehaviour
{
    [SerializeField] private float thickness = 1.12f;
    [SerializeField] private Color color = Color.white;

    private bool initialized;

    public void SetVisible(bool value)
    {
        if (value && !initialized)
        {
            initialized = true;
            Apply();
        }

        if (gameObject.activeSelf != value) gameObject.SetActive(value);
    }

    private void Apply()
    {
        var material = BuildMaterial();
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            int slots = Mathf.Max(1, renderer.sharedMaterials.Length);
            var materials = new Material[slots];
            for (int i = 0; i < slots; i++) materials[i] = material;

            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        transform.localScale *= thickness;
    }

    private Material BuildMaterial()
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        var material = new Material(shader);
        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Front);
        return material;
    }
}
