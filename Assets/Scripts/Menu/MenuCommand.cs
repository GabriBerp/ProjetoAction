// Ação que um objeto físico do esconderijo pede ao HideoutMenu.
// Fica em enum para o construtor da cena ligar cada objeto sem depender de UnityEvent.
public enum MenuCommand
{
    None,
    Play,
    Exit,
    Back,
    Skin,
    EnterGame,
    Continue,
    Accessibility,
    AdjustOption,
    SaveOptions
}
