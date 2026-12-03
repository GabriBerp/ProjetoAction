using UnityEngine;

// Botão que é um objeto do mundo (o rato, o X de tábuas, um rato de skin).
// O MenuPointer é quem faz o raycast: aqui só mora o estado de foco e o comando.
[RequireComponent(typeof(Collider))]
public class MenuButton : MonoBehaviour
{
    [SerializeField] private MenuCommand command;
    [SerializeField] private int skinIndex = -1;
    [SerializeField] private MenuOutline[] outlines;
    [SerializeField] private HideoutMenu menu;

    private void Start()
    {
        if (menu == null) menu = FindAnyObjectByType<HideoutMenu>();
    }

    public MenuCommand Command => command;
    public int SkinIndex => skinIndex;
    public bool Available { get; private set; } = true;

    public void Init(HideoutMenu owner, MenuCommand value, int index, params MenuOutline[] hoverOutlines)
    {
        menu = owner;
        command = value;
        skinIndex = index;
        outlines = hoverOutlines;
    }

    // Botão de outro canto do esconderijo não responde enquanto a câmera não chega lá.
    public void SetAvailable(bool value)
    {
        Available = value;
        if (!value) SetHovered(false);
    }

    // Borda branca só no objeto sob o mouse; um foco por vez.
    public void SetHovered(bool hovered)
    {
        if (outlines == null) return;

        foreach (var outline in outlines)
            if (outline != null) outline.SetVisible(hovered);
    }

    public void Press()
    {
        if (menu != null) menu.Handle(this);
    }
}
