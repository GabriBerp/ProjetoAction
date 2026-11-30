using Unity.Netcode;
using UnityEditor;
using UnityEngine;

// Menu temporario de teste (remover depois): sem input sintetico.
public static class LanTestMenu
{
    [MenuItem("ProjetoAction/Teste LAN/1 Hospedar")]
    private static void Host()
    {
        NetworkSession.PlayHost();
    }

    [MenuItem("ProjetoAction/Teste LAN/2 Entrar 127.0.0.1")]
    private static void Join()
    {
        NetworkSession.PlayClient("127.0.0.1");
    }

    [MenuItem("ProjetoAction/Teste LAN/7 Estado local")]
    private static void LocalState()
    {
        var root = LocalPlayer.Root;
        var camera = LocalPlayer.Camera;
        var manager = NetworkManager.Singleton;

        int cameras = 0;
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
            if (cam.enabled) cameras++;

        int listeners = 0;
        foreach (var listener in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude))
            if (listener.enabled) listeners++;

        if (manager != null && manager.IsListening && manager.LocalClient != null)
        {
            var ownObject = manager.LocalClient.PlayerObject;
            Debug.Log($"[teste] playerObject={(ownObject != null ? ownObject.name + "@" + Pos(ownObject.transform.position) : "nenhum")}");
        }

        foreach (var each in Object.FindObjectsByType<PlayerLook>(FindObjectsInactive.Include))
        {
            var net = each.GetComponentInParent<NetworkObject>();
            var cam = each.GetComponentInChildren<Camera>(true);
            Debug.Log($"[teste] copia {each.name}@{Pos(each.transform.position)} ativa={each.isActiveAndEnabled} " +
                      $"donoNet={(net != null && net.IsOwner)} camera={(cam != null ? cam.name + ":" + (cam.isActiveAndEnabled ? "ligada" : "desligada") : "nenhuma")}");
        }

        Debug.Log($"[teste] root={(root != null ? Pos(root.position) : "nenhum")} " +
                  $"camera={(camera != null ? camera.name + "@" + Pos(camera.transform.position) : "nenhuma")} " +
                  $"cameraDoRoot={(camera != null && root != null && camera.transform.IsChildOf(root))} " +
                  $"camerasLigadas={cameras} ouvintesLigados={listeners} " +
                  $"cameraMain={(Camera.main != null ? Camera.main.name : "nenhuma")} " +
                  $"donoLocal={(manager != null && manager.IsListening ? manager.LocalClientId.ToString() : "-")}");
    }

    [MenuItem("ProjetoAction/Teste LAN/6 Varredura")]
    private static void Scan()
    {
        var manager = NetworkManager.Singleton;
        if (manager != null)
        {
            Debug.Log($"[teste] host={manager.IsHost} servidor={manager.IsServer} cliente={manager.IsClient} " +
                      $"localId={manager.LocalClientId} clientes={manager.ConnectedClientsIds.Count} " +
                      $"playerLocal={(manager.LocalClient != null && manager.LocalClient.PlayerObject != null ? manager.LocalClient.PlayerObject.name : "nenhum")}");

            foreach (var pair in manager.SpawnManager.SpawnedObjects)
                Debug.Log($"[teste] spawn {pair.Key} {pair.Value.name}@{Pos(pair.Value.transform.position)} dono={pair.Value.OwnerClientId}");
        }

        foreach (var each in Resources.FindObjectsOfTypeAll<PlayerLook>())
            Debug.Log($"[teste] lookTotal {each.name}@{Pos(each.transform.position)} cena={each.gameObject.scene.name} " +
                      $"ativo={each.gameObject.activeInHierarchy} ligado={each.enabled}");

        foreach (var each in Resources.FindObjectsOfTypeAll<Camera>())
            Debug.Log($"[teste] camTotal {each.name}@{Pos(each.transform.position)} cena={each.gameObject.scene.name} " +
                      $"ativo={each.gameObject.activeInHierarchy} ligado={each.enabled} tag={each.tag} raiz={each.transform.root.name}");

        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            LogTree(root.transform, 0);
    }

    private static void LogTree(Transform node, int depth)
    {
        var look = node.GetComponent<PlayerLook>();
        var net = node.GetComponent<NetworkObject>();
        var cam = node.GetComponent<Camera>();
        if (look != null || net != null || cam != null || node.name.StartsWith("Jogador") || node.name.StartsWith("Rato"))
        {
            string marks = (look != null ? " [look]" : "") + (net != null ? $" [net dono={net.IsOwner}]" : "")
                         + (cam != null ? " [camera]" : "") + (node.gameObject.activeSelf ? "" : " [inativo]");
            Debug.Log($"[teste] arvore {new string('>', depth)}{node.name}@{Pos(node.position)}{marks}");
        }

        foreach (Transform child in node) LogTree(child, depth + 1);
    }

    [MenuItem("ProjetoAction/Teste LAN/8 Montar alvo de foco")]
    private static void BuildTarget()
    {
        var root = LocalPlayer.Root;
        var camera = LocalPlayer.Camera;
        if (root == null || camera == null) { Debug.Log("[teste] sem jogador local"); return; }

        if (Object.FindAnyObjectByType<DiegeticInteractor>() == null)
            root.gameObject.AddComponent<DiegeticInteractor>();

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "AlvoLocal";
        go.transform.position = camera.transform.position + camera.transform.forward * 0.9f;
        go.transform.localScale = Vector3.one * 0.12f;

        var target = go.AddComponent<DiegeticInteractable>();
        target.SetLabels("Teste", "");

        Debug.Log($"[teste] alvo em {Pos(go.transform.position)}");
    }

    [MenuItem("ProjetoAction/Teste LAN/9 Foco local")]
    private static void LocalFocus()
    {
        var camera = LocalPlayer.Camera;
        int focused = 0;

        foreach (var interactable in Object.FindObjectsByType<DiegeticInteractable>(FindObjectsInactive.Exclude))
        {
            if (!interactable.Focused) continue;
            focused++;
            Debug.Log($"[teste] foco={interactable.name}@{Pos(interactable.transform.position)} " +
                      $"camera={Pos(camera != null ? camera.transform.position : Vector3.zero)}");
        }

        Debug.Log($"[teste] focados={focused}");
    }

    private static string Pos(Vector3 value) => $"({value.x:F2},{value.z:F2})";
}
