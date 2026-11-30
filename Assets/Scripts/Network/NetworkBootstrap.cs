using System.Collections;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

// Dono do NetworkManager na cena de partida. Um codigo de gameplay so:
// single = host local no loopback, hospedar = host na LAN, entrar = cliente com IP.
[RequireComponent(typeof(NetworkManager))]
public class NetworkBootstrap : MonoBehaviour
{
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private ushort port = 7777;
    [SerializeField] private int maxPlayers = 4;

    private const string HideoutScene = "MainMenu";

    private NetworkManager manager;
    private LanBeacon beacon;
    private bool joined;    // o cliente chegou a estar dentro da partida
    private bool returning; // a volta ao esconderijo ja esta em andamento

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

        // O host compara esta versao na aprovacao e recusa build diferente.
        manager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(NetworkVersion.Value);
        joined = false;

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
        else
        {
            joined = true;
            Debug.Log($"[rede] conectado ao host (cliente {id})");
        }
    }

    private void OnClientDisconnected(ulong id)
    {
        Debug.Log($"[rede] cliente {id} saiu");

        // Sem host nao ha partida: o cliente volta ao esconderijo com o motivo no radio.
        if (manager.IsHost || NetworkSession.Mode != GameMode.Client) return;
        if (id != manager.LocalClientId) return;

        // O host manda o motivo na recusa ("Sala cheia", "Versao diferente"); sem motivo
        // o recado cai no que da para saber deste lado.
        string reason = manager.DisconnectReason;

        if (string.IsNullOrEmpty(reason))
            reason = joined ? "Caiu da sala: o host saiu" : $"Sem resposta em {NetworkSession.Address}";

        ReturnToHideout(reason);
    }

    private void ReturnToHideout(string reason)
    {
        if (returning) return;
        returning = true;

        NetworkSession.SetReturnReason(reason);
        Debug.Log($"[rede] voltando ao esconderijo: {reason}");

        // O fader vive fora da cena: a troca termina mesmo com este objeto destruido.
        ScreenFader.Instance.StartCoroutine(LoadHideout());
    }

    private IEnumerator LoadHideout()
    {
        yield return ScreenFader.Instance.FadeTo(1f, 0.5f);

        // O NetworkManager sobrevive a troca de cena; sem desligar, ele ficaria
        // tentando reconectar por baixo do esconderijo.
        if (manager != null && manager.IsListening) manager.Shutdown();

        var load = SceneManager.LoadSceneAsync(HideoutScene);
        if (load != null) while (!load.isDone) yield return null;

        yield return ScreenFader.Instance.FadeTo(0f, 0.6f);
    }

    // O host entra sem passar por aqui; o resto so entra se houver vaga.
    private void Approve(NetworkManager.ConnectionApprovalRequest request,
        NetworkManager.ConnectionApprovalResponse response)
    {
        // O payload e a versao da build do cliente (vazia quando ele nao manda nada).
        string version = request.Payload != null && request.Payload.Length > 0
            ? Encoding.UTF8.GetString(request.Payload)
            : "";

        if (!NetworkVersion.Matches(version))
        {
            response.Approved = false;
            response.CreatePlayerObject = false;
            response.Reason = $"Versao diferente (host {NetworkVersion.Value}, voce {(version == "" ? "?" : version)})";
            Debug.Log($"[rede] conexao recusada: versao '{version}'");
            return;
        }

        bool full = manager.ConnectedClientsIds.Count >= maxPlayers;

        response.Approved = !full;
        response.CreatePlayerObject = !full;

        if (full)
        {
            response.Reason = "Sala cheia";
            return;
        }

        beacon?.SetPlayers(manager.ConnectedClientsIds.Count + 1);
    }
}
