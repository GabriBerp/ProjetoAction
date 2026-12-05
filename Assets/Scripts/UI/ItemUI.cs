using TMPro;
using UnityEngine;

// Mostra o item da mÃ£o: barra 3D de durabilidade para armas corpo a corpo,
// muniÃ§Ã£o atual/reserva para armas de fogo. MÃ£o vazia = tudo escondido.
public class ItemUI : MonoBehaviour
{
    [Header("Barra de durabilidade (unidades do Canvas)")]
    [SerializeField] private Vector3 barCenter = new Vector3(292f, -146f, 44.6f);
    [SerializeField] private Vector2 barSize = new Vector2(160f, 12f);
    [SerializeField] private float barDepth = 2f;

    [Header("MuniÃ§Ã£o")]
    [SerializeField] private Vector3 ammoPosition = new Vector3(232f, -118f, 0f);
    [SerializeField] private float ammoFontSize = 22f;

    private PlayerHand hand;
    private SwingWeapon weapon;
    private Gun gun;

    private RectTransform content;
    private GameObject barRoot;
    private Transform fill;
    private TextMeshProUGUI ammo;
    private TextMeshProUGUI itemName;

    private void Start()
    {
        ((RectTransform)transform).anchoredPosition = Vector2.zero;
        hand = FindAnyObjectByType<PlayerHand>();

        DioramaUI.Clear(transform);

        var contentGo = new GameObject("Conteudo", typeof(RectTransform));
        contentGo.layer = gameObject.layer;
        content = contentGo.GetComponent<RectTransform>();
        content.SetParent(transform, false);
        content.anchorMin = new Vector2(0.5f, 0.5f);
        content.anchorMax = new Vector2(0.5f, 0.5f);
        content.pivot = new Vector2(0.5f, 0.5f);
        content.sizeDelta = Vector2.zero;
        content.anchoredPosition = Vector2.zero;

        BuildBar();

        ammo = DioramaUI.Label(content, "Municao", ammoPosition, new Vector2(220f, 34f),
            ammoFontSize, TextAlignmentOptions.Right);
        itemName = DioramaUI.Label(content, "Nome", new Vector3(232f, -146f, 0f), new Vector2(220f, 34f),
            ammoFontSize, TextAlignmentOptions.Right);

        ammo.color = itemName.color = new Color(1f,.88f,.64f);
        if (hand != null) hand.HeldChanged += OnHeldChanged;
        OnHeldChanged(hand != null ? hand.Held : null);
    }

    private void OnDestroy()
    {
        if (hand != null) hand.HeldChanged -= OnHeldChanged;
    }

    private void BuildBar()
    {
        var background = DioramaUI.Solid(new Color(.20f, .12f, .08f));
        var fillMaterial = DioramaUI.Solid(new Color(1f, .70f, .27f));

        barRoot = new GameObject("Barra");
        barRoot.layer = gameObject.layer;
        barRoot.transform.SetParent(content, false);

        DioramaUI.Part(barRoot.transform, PrimitiveType.Cube, "FundoBarra",
            barCenter, new Vector3(barSize.x, barSize.y + 4f, barDepth), background);

        fill = DioramaUI.Part(barRoot.transform, PrimitiveType.Cube, "Durabilidade",
            barCenter, new Vector3(barSize.x, barSize.y, barDepth * 1.2f), fillMaterial).transform;

        barRoot.SetActive(false);
    }

    private void OnHeldChanged(IPickable item)
    {
        var component = item as Component;
        weapon = component != null ? component.GetComponent<SwingWeapon>() : null;
        gun = component != null ? component.GetComponent<Gun>() : null;

        content.gameObject.SetActive(item != null);
        barRoot.SetActive(weapon != null);
        ammo.gameObject.SetActive(gun != null);

        itemName.gameObject.SetActive(item != null);
        if (component != null)
        {
            itemName.text = component.gameObject.name.Replace("(Clone)", "").Trim();
            itemName.rectTransform.anchoredPosition3D = weapon != null ? ammoPosition : new Vector3(ammoPosition.x, ammoPosition.y - 32f, ammoPosition.z);
        }

        UpdateValues();
    }

    private void Update()
    {
        if (content != null && content.gameObject.activeSelf) UpdateValues();
    }

    private void UpdateValues()
    {
        if (weapon != null && fill != null)
        {
            float fraction = weapon.MaxDurability > 0
                ? Mathf.Clamp01(weapon.Durability / (float)weapon.MaxDurability)
                : 0f;

            float width = Mathf.Max(0f, barSize.x * fraction);
            fill.localScale = new Vector3(width, barSize.y, barDepth * 1.2f);
            fill.localPosition = new Vector3(
                barCenter.x - barSize.x * 0.5f + width * 0.5f,
                barCenter.y,
                barCenter.z);
        }

        if (gun != null && ammo != null)
            ammo.text = gun.CurrentAmmo + " / " + (gun.CurrentAmmo + gun.ReserveAmmo);
    }
}

