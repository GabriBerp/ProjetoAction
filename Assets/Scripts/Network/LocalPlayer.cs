using Unity.Netcode;
using UnityEngine;

// Jogador deste processo. Em rede existem uma copia por jogador na cena, entao
// Camera.main e FindAnyObjectByType<PlayerLook> acertam "o primeiro que aparecer":
// camera, prompt, dialogo e skin precisam mirar sempre o corpo que este processo controla.
public static class LocalPlayer
{
    private static PlayerLook look;
    private static Camera camera;

    public static PlayerLook Look
    {
        get
        {
            // Destroyed-object vira null: trocar de cena ou de jogador refaz a busca.
            if (look != null) return look;

            look = Find();
            camera = null;
            return look;
        }
    }

    public static Transform Root => Look != null ? Look.transform : null;

    public static Camera Camera
    {
        get
        {
            var owner = Look;
            if (owner == null) return UnityEngine.Camera.main;

            // Antes do spawn de rede a busca pode ter caido em Camera.main: refaz enquanto
            // a camera guardada nao for a do corpo deste processo.
            if (camera != null && camera.transform.IsChildOf(owner.transform)) return camera;

            camera = null;
            foreach (var each in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                if (!each.transform.IsChildOf(owner.transform)) continue;
                camera = each;
                break;
            }

            if (camera == null) camera = UnityEngine.Camera.main;
            return camera;
        }
    }

    // Sem domain reload o static guardaria o jogador da sessao anterior.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        look = null;
        camera = null;
    }

    private static PlayerLook Find()
    {
        // O jogador deste processo e o PlayerObject do cliente local: mais direto que varrer a cena.
        var manager = NetworkManager.Singleton;
        if (manager != null && manager.IsListening && manager.LocalClient != null && manager.LocalClient.PlayerObject != null)
        {
            var own = manager.LocalClient.PlayerObject.GetComponentInChildren<PlayerLook>(true);
            if (own != null) return own;
        }

        var all = Object.FindObjectsByType<PlayerLook>(FindObjectsInactive.Exclude);
        if (all.Length == 0) return null;
        if (all.Length == 1) return all[0];

        // Em rede vale a copia com dono local; as outras sao corpos remotos.
        foreach (var candidate in all)
        {
            var net = candidate.GetComponentInParent<NetworkObject>();
            if (net != null && net.IsOwner) return candidate;
        }

        foreach (var candidate in all)
        {
            var gate = candidate.GetComponentInParent<PlayerNetworkGate>();
            if (gate != null && gate.IsOwner) return candidate;
        }

        return all[0];
    }
}
