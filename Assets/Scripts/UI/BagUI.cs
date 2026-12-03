using System.Collections.Generic;
using UnityEngine;

// Slots da sacola. O primeiro item a sair (topo da pilha LIFO) fica no slot da frente;
// os seguintes ficam atrÃ¡s e ligeiramente abaixo, como cartas empilhadas em profundidade.
// No Canvas, +z afasta da cÃ¢mera: por isso o empilhamento soma z e as peÃ§as de dentro usam z negativo.
public class BagUI : MonoBehaviour
{
    [Header("Layout (unidades do Canvas)")]
    [Tooltip("Centro do slot do item que sai primeiro.")]
    [SerializeField] private Vector3 firstSlot = new Vector3(-330f, 108f, 70f);
    [SerializeField] private Vector2 slotSize = new Vector2(46f, 34f);
    [SerializeField] private float slotSpacing = 30f;
    [SerializeField] private float depthStep = 10f;

    private PlayerHand hand;
    private Backpack bag;
    private Transform content;

    private Material frameMaterial;
    private Material slotMaterial;
    private Material meleeMaterial;
    private Material gunMaterial;
    private Material consumableMaterial;
    private Material otherMaterial;

    private void Start()
    {
        hand = FindAnyObjectByType<PlayerHand>();
        if (hand != null) bag = hand.Bag;

        DioramaUI.Clear(transform);

        content = new GameObject("Conteudo").transform;
        content.gameObject.layer = gameObject.layer;
        content.SetParent(transform, false);

        frameMaterial = DioramaUI.Solid(new Color(0.16f, 0.16f, 0.19f));
        slotMaterial = DioramaUI.Solid(new Color(0.05f, 0.05f, 0.06f));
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
    }

    private void Rebuild()
    {
        if (content == null) return;

        for (int i = content.childCount - 1; i >= 0; i--)
            Destroy(content.GetChild(i).gameObject);

        int index = 0;
        if (bag != null)
        {
            // Items enumera do topo (prÃ³ximo a sair) para a base.
            foreach (var item in bag.Items)
            {
                BuildSlot(index, item);
                index++;
            }
        }

        content.gameObject.SetActive(index > 0);
    }

    private void BuildSlot(int index, IPickable item)
    {
        var component = item as Component;
        if (component == null) return;

        var root = new GameObject("Slot" + (index + 1)).transform;
        root.SetParent(content, false);
        root.localPosition = firstSlot + new Vector3(0f, -index * slotSpacing, index * depthStep);

        // Moldura + fundo do slot.
        DioramaUI.Part(root, PrimitiveType.Cube, "Moldura", Vector3.zero,
            new Vector3(slotSize.x, slotSize.y, 2f), frameMaterial);
        DioramaUI.Part(root, PrimitiveType.Cube, "Fundo", new Vector3(0f, 0f, -1.2f),
            new Vector3(slotSize.x - 6f, slotSize.y - 6f, 1.6f), slotMaterial);

        BuildIcon(root, component);
        var label = DioramaUI.Label(root, "ItemName", new Vector3(0,-12,-4), new Vector2(44,12), 6, TMPro.TextAlignmentOptions.Center);
        label.text = component.name.Split('_')[0];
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

