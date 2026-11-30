using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

// Escuta o anuncio das salas da LAN enquanto o rato esta no esconderijo.
// O mural e o painel leem daqui: uma entrada por endereco, validade curta.
public class RoomDirectory : MonoBehaviour
{
    // Sala sumida ha mais que isso sai do mural (o host anuncia a cada segundo).
    private const float RoomLifetime = 3.5f;

    public class LanRoom
    {
        public string Address;
        public string Name;
        public string Version;
        public int Port;
        public int Players;
        public int MaxPlayers;
        public float SeenAt;

        // Sala de build diferente aparece no mural, mas nao aceita entrada.
        public bool Compatible => NetworkVersion.Matches(Version);
    }

    private readonly Dictionary<string, LanRoom> rooms = new Dictionary<string, LanRoom>();
    private IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);

    private UdpClient socket;
    private float cleanup;

    public LanRoom Best { get; private set; }

    private void OnEnable() => StartListening();

    private void OnDisable() => StopListening();

    private void Update()
    {
        if (socket != null)
        {
            while (socket.Available > 0)
                Parse(socket.Receive(ref remote), remote.Address.ToString());
        }

        cleanup -= Time.deltaTime;
        if (cleanup > 0f) return;

        cleanup = 0.5f;
        Prune();
    }

    private void StartListening()
    {
        if (socket != null) return;

        try
        {
            socket = new UdpClient();
            socket.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            socket.Client.Bind(new IPEndPoint(IPAddress.Any, LanBeacon.DiscoveryPort));
            socket.EnableBroadcast = true;
        }
        catch (SocketException e)
        {
            Debug.LogWarning($"[rede] mural sem escuta: {e.Message}");
            socket?.Dispose();
            socket = null;
        }
    }

    private void StopListening()
    {
        socket?.Dispose();
        socket = null;
        rooms.Clear();
        Best = null;
    }

    private void Parse(byte[] bytes, string address)
    {
        var text = Encoding.UTF8.GetString(bytes);
        var parts = text.Split('|');
        if (parts.Length != 6 || parts[0] != LanBeacon.Tag) return;

        if (!int.TryParse(parts[3], out int port)) return;
        if (!int.TryParse(parts[4], out int players)) return;
        if (!int.TryParse(parts[5], out int maxPlayers)) return;

        rooms[address] = new LanRoom
        {
            Address = address,
            Name = parts[1],
            Version = parts[2],
            Port = port,
            Players = players,
            MaxPlayers = maxPlayers,
            SeenAt = Time.realtimeSinceStartup
        };
    }

    private void Prune()
    {
        var stale = new List<string>();

        foreach (var pair in rooms)
            if (Time.realtimeSinceStartup - pair.Value.SeenAt > RoomLifetime)
                stale.Add(pair.Key);

        foreach (var key in stale) rooms.Remove(key);

        LanRoom newest = null;
        foreach (var room in rooms.Values)
            if (newest == null || room.SeenAt > newest.SeenAt)
                newest = room;

        Best = newest;
    }

    private void OnDestroy() => StopListening();
}
