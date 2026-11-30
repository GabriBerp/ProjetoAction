using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

// Anuncia a sala do host na LAN para o mural do esconderijo.
// Sem descoberta o cliente teria que digitar IP antes de saber que a sala existe.
public class LanBeacon : MonoBehaviour
{
    public const int DiscoveryPort = 47777;

    // Tag do protocolo: mural e anuncio combinam nesta string.
    public const string Tag = "ProjetoAction/1";

    private UdpClient socket;
    private IPEndPoint broadcast;
    private IPEndPoint loopback;
    private string room = "Sala";
    private ushort port;
    private int maxPlayers;
    private int players;
    private float timer;

    public static LanBeacon Begin(Transform parent, ushort port, int maxPlayers, int players)
    {
        var go = new GameObject("Beacon");
        go.transform.SetParent(parent, false);

        var beacon = go.AddComponent<LanBeacon>();
        beacon.StartBeacon(port, maxPlayers, players);
        return beacon;
    }

    private void StartBeacon(ushort port, int maxPlayers, int players)
    {
        this.port = port;
        this.maxPlayers = maxPlayers;
        this.players = players;

        if (!string.IsNullOrEmpty(SystemInfo.deviceName)) room = SystemInfo.deviceName;

        try
        {
            socket = new UdpClient { EnableBroadcast = true };
            broadcast = new IPEndPoint(IPAddress.Broadcast, DiscoveryPort);
            loopback = new IPEndPoint(IPAddress.Loopback, DiscoveryPort);
        }
        catch (SocketException e)
        {
            Debug.LogWarning($"[rede] beacon indisponivel: {e.Message}");
            socket = null;
        }

        Send();
    }

    public void SetPlayers(int count)
    {
        players = count;
        Send();
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = 1f;
        Send();
    }

    private void Send()
    {
        if (socket == null) return;

        // A versao vai junto: o mural recusa sala de build diferente sem nem tentar entrar.
        var bytes = Encoding.UTF8.GetBytes($"{Tag}|{room}|{NetworkVersion.Value}|{port}|{players}|{maxPlayers}");

        try
        {
            socket.Send(bytes, bytes.Length, broadcast);
            // No mesmo computador o broadcast nem sempre volta para o proprio host;
            // o loopback garante que a sala apareca para quem testa com duas instancias.
            socket.Send(bytes, bytes.Length, loopback);
        }
        catch (SocketException e)
        {
            Debug.LogWarning($"[rede] anuncio da sala falhou: {e.Message}");
        }
    }

    private void OnDestroy() => socket?.Dispose();
}
