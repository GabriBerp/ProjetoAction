using UnityEngine;

// Painel do esconderijo: mostra a sala encontrada no mural e leva o rato ate ela.
// Sem sala na LAN o objeto fica indisponivel e diz por que, em vez de sumir.
public class RoomPanel : MonoBehaviour
{
    [SerializeField] private MenuRoom room;
    [SerializeField] private RoomDirectory directory;
    [SerializeField] private DiegeticInteractable interactable;
    [SerializeField] private DiegeticLabel display;

    private float refresh;
    private string shownLabel;
    private string shownDisplay;

    public void SetRoom(MenuRoom value) => room = value;
    public void SetDirectory(RoomDirectory value) => directory = value;
    public void SetInteractable(DiegeticInteractable value) => interactable = value;
    public void SetDisplay(DiegeticLabel value) => display = value;

    private void Update()
    {
        refresh -= Time.deltaTime;
        if (refresh > 0f) return;

        refresh = 0.25f;
        Refresh(directory != null ? directory.Best : null);
    }

    private void Refresh(RoomDirectory.LanRoom best)
    {
        if (interactable == null) return;

        bool available = best != null;
        interactable.CanInteract = available;

        string label = available ? $"Entrar na sala {best.Name}" : "";
        if (label != shownLabel)
        {
            shownLabel = label;
            interactable.SetLabels(label, "Sem sala na rede");
        }

        if (display == null) return;

        string text = available ? $"{best.Address}  {best.Players}/{best.MaxPlayers}" : "";
        if (text == shownDisplay) return;

        shownDisplay = text;
        display.SetText(text);
        display.SetVisible(available);
    }

    // Chamado pelo DiegeticInteractable do painel (olhar + tecla).
    public void Activate()
    {
        var best = directory != null ? directory.Best : null;
        if (best == null || room == null) return;

        room.BeginClient(best.Address);
    }
}
