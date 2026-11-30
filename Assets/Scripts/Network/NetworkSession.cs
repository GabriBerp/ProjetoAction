using UnityEngine;

// Intencao da sessao escolhida no esconderijo, antes de carregar a partida.
// Rodar a cena de partida direto (Play no Editor) continua sendo single.
public enum GameMode
{
    Single,
    Host,
    Client
}

public static class NetworkSession
{
    public static GameMode Mode { get; private set; } = GameMode.Single;

    // Endereco do host, lido pelo NetworkBootstrap do lado cliente.
    public static string Address { get; private set; } = "127.0.0.1";

    // Por que a partida devolveu o rato ao esconderijo; o radio mostra e limpa.
    public static string ReturnReason { get; private set; } = "";

    public static void SetReturnReason(string reason) => ReturnReason = reason ?? "";

    public static void ClearReturnReason() => ReturnReason = "";

    public static void PlaySingle()
    {
        Mode = GameMode.Single;
        Address = "127.0.0.1";
    }

    public static void PlayHost()
    {
        Mode = GameMode.Host;
        Address = "0.0.0.0";
    }

    public static void PlayClient(string address)
    {
        Mode = GameMode.Client;
        Address = string.IsNullOrWhiteSpace(address) ? "127.0.0.1" : address;
    }

    // Sem domain reload a intencao de uma sessao anterior sobreviveria para a proxima.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        PlaySingle();
        ClearReturnReason();
    }
}
