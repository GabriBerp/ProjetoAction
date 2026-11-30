using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

// Painel do esconderijo: mostra a sala encontrada no mural, aceita IP digitado com o
// painel em foco e leva o rato ate ela. Teclado de verdade, visor no mundo (ADR-0006).
public class RoomPanel : MonoBehaviour
{
    [SerializeField] private MenuRoom room;
    [SerializeField] private RoomDirectory directory;
    [SerializeField] private DiegeticInteractable interactable;
    [SerializeField] private DiegeticLabel display;
    [SerializeField] private int maxAddressLength = 15;

    private readonly StringBuilder typed = new StringBuilder();
    private float refresh;
    private string shownLabels;
    private string shownDisplay;

    public void SetRoom(MenuRoom value) => room = value;
    public void SetDirectory(RoomDirectory value) => directory = value;
    public void SetInteractable(DiegeticInteractable value) => interactable = value;
    public void SetDisplay(DiegeticLabel value) => display = value;

    private void Update()
    {
        ReadKeyboard();

        refresh -= Time.deltaTime;
        if (refresh > 0f) return;

        refresh = 0.25f;
        Refresh(directory != null ? directory.Best : null);
    }

    // Os digitos valem com o painel em foco: o teclado aqui e o teclado do painel.
    private void ReadKeyboard()
    {
        if (interactable == null || !interactable.Focused) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard[Key.Backspace].wasPressedThisFrame)
        {
            if (typed.Length > 0) typed.Length--;
            return;
        }

        if (keyboard[Key.Escape].wasPressedThisFrame)
        {
            typed.Clear();
            return;
        }

        if (typed.Length >= maxAddressLength) return;

        for (int digit = 0; digit <= 9; digit++)
        {
            if (!keyboard[Key.Digit0 + digit].wasPressedThisFrame) continue;

            typed.Append((char)('0' + digit));
            return;
        }

        if (typed.Length > 0 && keyboard[Key.Period].wasPressedThisFrame)
            typed.Append('.');
    }

    private void Refresh(RoomDirectory.LanRoom best)
    {
        if (interactable == null) return;

        string text;
        bool available;
        string idle;
        string locked;

        if (typed.Length > 0)
        {
            string address = typed.ToString();
            available = IsAddress(address);
            text = available ? address : $"{address}_";
            idle = $"Entrar em {address}";
            locked = "IP incompleto";
        }
        else if (best == null)
        {
            available = false;
            text = "Sem sala — digite o IP";
            idle = "";
            locked = "Sem sala na rede";
        }
        else if (!best.Compatible)
        {
            available = false;
            text = $"{best.Address}  versao {best.Version}";
            idle = "";
            locked = $"Versao diferente (host {best.Version})";
        }
        else
        {
            available = true;
            text = $"{best.Address}  {best.Players}/{best.MaxPlayers}";
            idle = $"Entrar na sala {best.Name}";
            locked = "";
        }

        interactable.CanInteract = available;

        string labels = $"{idle}\u0000{locked}";
        if (labels != shownLabels)
        {
            shownLabels = labels;
            interactable.SetLabels(idle, locked);
        }

        if (display == null) return;

        if (text != shownDisplay)
        {
            shownDisplay = text;
            display.SetText(text);
        }

        display.SetVisible(true);
    }

    // Coloca um endereco no visor como se tivesse sido discado no painel.
    public void Dial(string address)
    {
        typed.Clear();
        typed.Append(address ?? "");
    }

    // Chamado pelo DiegeticInteractable do painel (olhar + tecla).
    public void Activate()
    {
        if (room == null) return;

        if (typed.Length > 0)
        {
            string address = typed.ToString();
            if (!IsAddress(address)) return;

            typed.Clear();
            room.BeginClient(address);
            return;
        }

        var best = directory != null ? directory.Best : null;
        if (best == null || !best.Compatible) return;

        room.BeginClient(best.Address);
    }

    // Quatro numeros de 0 a 255 separados por ponto.
    private static bool IsAddress(string value)
    {
        var parts = value.Split('.');
        if (parts.Length != 4) return false;

        foreach (var part in parts)
        {
            if (part.Length == 0 || part.Length > 3) return false;
            if (!int.TryParse(part, out int number)) return false;
            if (number < 0 || number > 255) return false;
        }

        return true;
    }
}
