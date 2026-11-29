using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

// Dono do NetworkManager na cena de partida. Um codigo de gameplay so:
// single = host local no loopback, hospedar = host na LAN, entrar = cliente com IP.
[RequireComponent(typeof(NetworkManager))]
public class NetworkBootstrap : MonoBehaviour
{
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private ushort port = 7777;
    [SerializeField] private int maxPlayers = 4;

    private NetworkManager manager;
    private LanBeacon beacon;

    private void Awake()
    {
        manager = GetComponent<NetworkManager>();

        // O proprio NGO registra o PlayerPrefab; registrar de novo gera
        // "duplicate GlobalObjectIdHash" e remove o prefab da lista.
        if (playerPrefab != null) manager.NetworkConfig.PlayerPrefab = playerPrefab;

        // O cliente carrega a partida pelo fluxo local do esconderijo; ninguem
        // recebe cena pela rede, entao os dois lados precisam estar na mesma cena.
        manager.NetworkConfig.EnableSceneManagement = false;

        // Precisa valer nos dois lados: sem isso o pedido de conexao do cliente sai sem
        // o payload de aprovacao e o host responde "possible NetworkConfig mismatch".
        manager.NetworkConfig.ConnectionApproval = true;
    }

    private void Start()
    {
        if (manager.IsListening) return;

        switch (NetworkSession.Mode)
        {
            case GameMode.Host:
                StartHost("0.0.0.0", "LAN");
                break;
            case GameMode.Client:
                StartClient();
                break;
            default:
                StartHost("127.0.0.1", "singleplayer");
                break;
        }
    }

    private void StartHost(string address, string label)
    {
        var transport = GetComponent<UnityTransport>();
        if (transport == null)
        {
            Debug.LogError("[rede] UnityTransport ausente no NetworkManager.");
            return;
        }

        transport.SetConnectionData(address, port, address);

        if (manager.ConnectionApprovalCallback == null)
            manager.ConnectionApprovalCallback = Approve;

        manager.OnClientConnectedCallback -= OnClientConnected;
        manager.OnClientConnectedCallback += OnClientConnected;
        manager.OnClientDisconnectCallback -= OnClientDisconnected;
        manager.OnClientDisconnectCallback += OnClientDisconnected;

        if (!manager.StartHost())
        {
            Debug.LogError("[rede] StartHost falhou.");
            return;
        }

        Debug.Log($"[rede] host em {address}:{port} ({label})");

        // O beacon so existe no host: e dele que sai a plaquinha do mural.
        if (NetworkSession.Mode == GameMode.Host)
            beacon = LanBeacon.Begin(transform, port, maxPlayers, manager.ConnectedClientsIds.Count);
    }

    private void StartClient()
    {
        var transport = GetComponent<UnityTransport>();
        if (transport == null)
        {
            Debug.LogError("[rede] UnityTransport ausente no NetworkManager.");
            return;
        }

        transport.SetConnectionData(NetworkSession.Address, port);

        manager.OnClientConnectedCallback -= OnClientConnected;
        manager.OnClientConnectedCallback += OnClientConnected;
        manager.OnClientDisconnectCallback -= OnClientDisconnected;
        manager.OnClientDisconnectCallback += OnClientDisconnected;

        if (!manager.StartClient())
        {
            Debug.LogError($"[rede] StartClient falhou em {NetworkSession.Address}:{port}.");
            return;
        }

        Debug.Log($"[rede] conectando em {NetworkSession.Address}:{port}");
    }

    private void OnClientConnected(ulong id)
    {
        if (manager.IsHost) Debug.Log($"[rede] cliente {id} conectado");
        else Debug.Log($"[rede] conectado ao host (cliente {id})");
    }

    private void OnClientDisconnected(ulong id)
    {
        Debug.Log($"[rede] cliente {id} saiu");
    }

    // O host entra sem passar por aqui; o resto so entra se houver vaga.
    private void Approve(NetworkManager.ConnectionApprovalRequest request,
        NetworkManager.ConnectionApprovalResponse response)
    {
        bool full = manager.ConnectedClientsIds.Count >= maxPlayers;

        response.Approved = !full;
        response.CreatePlayerObject = !full;
        if (full) response.Reason = "Sala cheia";
        else beacon?.SetPlayers(manager.ConnectedClientsIds.Count + 1);
    }
}
