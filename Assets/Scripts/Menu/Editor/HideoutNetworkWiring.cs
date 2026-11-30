using UnityEditor.Events;
using UnityEngine;

// Liga radio e painel do esconderijo a escolha de sala (Fase 3 do plano).
// Arquivo separado para o construtor da cena continuar curto.
public static class HideoutNetworkWiring
{
    public static void Wire(Transform root, MenuRoom room, HideoutProps.Prop radio, HideoutProps.Prop panel)
    {
        // Radio: manivela hospeda a sala na LAN.
        UnityEventTools.AddVoidPersistentListener(radio.Interactable.onActivated, room.BeginHost);

        // Radio tambem conta por que o rato voltou (host caiu, sala sem resposta).
        var notice = radio.Root.AddComponent<MenuReturnNotice>();
        notice.SetDisplay(radio.Display);
        notice.SetIndicator(radio.Indicator);

        // Painel: disca para a sala que o mural achou (ou para um IP digitado) e entra como cliente.
        var directory = root.gameObject.AddComponent<RoomDirectory>();
        var roomPanel = panel.Root.AddComponent<RoomPanel>();
        roomPanel.SetRoom(room);
        roomPanel.SetDirectory(directory);
        roomPanel.SetInteractable(panel.Interactable);
        roomPanel.SetDisplay(panel.Display);

        UnityEventTools.AddVoidPersistentListener(panel.Interactable.onActivated, roomPanel.Activate);
    }
}
