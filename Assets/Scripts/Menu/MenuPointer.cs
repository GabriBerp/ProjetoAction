using UnityEngine;
using UnityEngine.InputSystem;

// Mira única do esconderijo: um raycast por frame a partir da câmera.
// Só objetos com MenuButton têm collider; sucata e móveis ficam fora do caminho.
public class MenuPointer : MonoBehaviour
{
    [SerializeField] private Camera view;
    [SerializeField] private HideoutMenu menu;
    [SerializeField] private float range = 8f;

    private MenuButton hovered;

    public void Init(Camera camera, HideoutMenu owner)
    {
        view = camera;
        menu = owner;
    }

    private void Start()
    {
        if (view == null) view = GetComponent<Camera>();
        if (menu == null) menu = FindAnyObjectByType<HideoutMenu>();
    }

    private void Update()
    {
        if (view == null || menu == null || !menu.AcceptsPointer)
        {
            SetHovered(null);
            return;
        }

        var mouse = Mouse.current;
        if (mouse == null) return;

        Ray ray = view.ScreenPointToRay(mouse.position.ReadValue());
        MenuButton target = null;

        // Só botões do canto atual respondem; um botão inativo não bloqueia o que está atrás.
        var hits = Physics.RaycastAll(ray, range, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            var candidate = hit.collider.GetComponentInParent<MenuButton>();
            if (candidate == null || !candidate.Available) continue;

            target = candidate;
            break;
        }

        SetHovered(target);

        if (target != null && mouse.leftButton.wasPressedThisFrame) target.Press();
    }

    private void SetHovered(MenuButton target)
    {
        if (hovered == target) return;

        if (hovered != null) hovered.SetHovered(false);
        hovered = target;
        if (hovered != null) hovered.SetHovered(true);
    }
}
