using System.IO;
using Unity.Cinemachine;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Fase 2: extrai o jogador da cozinha para um prefab de rede e deixa a cena
// pronta para o singleplayer rodar como host local (127.0.0.1).
// A cena e alterada: rodar de novo exige o jogador de volta na cena.
public static class PlayerNetworkBuilder
{
    private const string GameplayScene = "Assets/Scenes/SampleScene.unity";
    private const string PrefabPath = "Assets/Prefabs/Player/RatoRede.prefab";

    [MenuItem("ProjetoAction/Fase 2/Extrair jogador para prefab de rede")]
    public static void Build()
    {
        var scene = SceneManager.GetSceneByPath(GameplayScene);
        if (!scene.IsValid() || !scene.isLoaded)
            scene = EditorSceneManager.OpenScene(GameplayScene, OpenSceneMode.Single);

        var player = Object.FindAnyObjectByType<CharacterMotor>();
        if (player == null)
        {
            Debug.LogError("PlayerNetworkBuilder: nenhum CharacterMotor na cena. " +
                           "O jogador ja foi extraido ou a cena aberta nao e a de partida.");
            return;
        }

        BackupScene();

        var spawnPosition = player.transform.position;
        var spawnRotation = player.transform.rotation;

        // Copia solta: as referencias ao MainCamera da cena caem aqui e sao
        // refeitas dentro do prefab (camera e hold point do proprio rato).
        var copy = Object.Instantiate(player.gameObject);
        copy.name = "Rato";
        copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        Directory.CreateDirectory("Assets/Prefabs/Player");
        var prefab = PrefabUtility.SaveAsPrefabAsset(copy, PrefabPath);
        Object.DestroyImmediate(copy);

        if (prefab == null)
        {
            Debug.LogError("PlayerNetworkBuilder: falhou ao salvar o prefab do jogador.");
            return;
        }

        if (!ConfigurePrefab()) return;

        // O jogador passa a nascer pela rede, nao pela cena.
        Object.DestroyImmediate(player.gameObject);

        ConfigureScene(spawnPosition, spawnRotation, prefab);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
        {
            Debug.LogError("PlayerNetworkBuilder: falhou ao salvar a cena de partida.");
            return;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"Fase 2: jogador extraido para {PrefabPath}; cena pronta para host local.");
    }

    private static bool ConfigurePrefab()
    {
        var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var view = contents.GetComponentInChildren<CinemachineCamera>(true);
            if (view == null)
            {
                Debug.LogError("PlayerNetworkBuilder: CinemachineCamera nao encontrada no jogador.");
                return false;
            }

            var hand = contents.GetComponent<PlayerHand>();
            if (hand == null)
            {
                Debug.LogError("PlayerNetworkBuilder: PlayerHand nao encontrado no jogador.");
                return false;
            }

            var hold = BuildHoldPoint(view.transform);
            SetReference(hand, "cameraTransform", view.transform);
            SetReference(hand, "holdPoint", hold.transform);

            // A cena criava estes componentes depois do carregamento; o prefab precisa
            // deles porque o jogador agora nasce pela rede.
            if (contents.GetComponent<FallDamage>() == null) contents.AddComponent<FallDamage>();
            if (contents.GetComponent<PlayerSkin>() == null) contents.AddComponent<PlayerSkin>();

            if (contents.GetComponent<NetworkObject>() == null) contents.AddComponent<NetworkObject>();

            var netTransform = contents.GetComponent<NetworkTransform>();
            if (netTransform == null) netTransform = contents.AddComponent<NetworkTransform>();
            netTransform.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            netTransform.Interpolate = true;

            var gate = contents.GetComponent<PlayerNetworkGate>();
            if (gate == null) gate = contents.AddComponent<PlayerNetworkGate>();

            SetReference(gate, "viewRig", view);
            SetReference(gate, "look", contents.GetComponent<PlayerLook>());
            SetReference(gate, "moveInput", contents.GetComponent<PlayerMoveInput>());
            SetReference(gate, "hand", hand);
            SetReference(gate, "motor", contents.GetComponent<CharacterMotor>());
            SetReference(gate, "body", contents.GetComponent<Rigidbody>());

            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    // O hold point original ficava preso no MainCamera (escala 1). Dentro do rato a
    // cadeia de bones e escalada, entao a posicao/escala local compensa a perda.
    private static GameObject BuildHoldPoint(Transform view)
    {
        var existing = view.Find("HoldPoint");
        if (existing != null) return existing.gameObject;

        var scale = view.lossyScale;
        var hold = new GameObject("HoldPoint");
        hold.transform.SetParent(view, false);
        hold.transform.localPosition = new Vector3(0f / Safe(scale.x), -0.25f / Safe(scale.y), 0.25f / Safe(scale.z));
        hold.transform.localScale = new Vector3(1f / Safe(scale.x), 1f / Safe(scale.y), 1f / Safe(scale.z));

        return hold;
    }

    private static float Safe(float value) => Mathf.Abs(value) < 0.0001f ? 1f : value;

    private static void ConfigureScene(Vector3 spawnPosition, Quaternion spawnRotation, GameObject prefab)
    {
        var manager = Object.FindAnyObjectByType<NetworkManager>();
        if (manager == null)
        {
            var go = new GameObject("REDE");
            manager = go.AddComponent<NetworkManager>();

            if (manager.NetworkConfig == null) manager.NetworkConfig = new NetworkConfig();

            var transport = go.AddComponent<UnityTransport>();
            manager.NetworkConfig.NetworkTransport = transport;

            var bootstrap = go.AddComponent<NetworkBootstrap>();
            SetReference(bootstrap, "playerPrefab", prefab);
        }

        if (Object.FindAnyObjectByType<NetworkSpawnPoint>() == null)
        {
            var point = new GameObject("Ninho");
            point.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            point.AddComponent<NetworkSpawnPoint>();
        }
    }

    private static void BackupScene()
    {
        Directory.CreateDirectory(".backups");
        var stamp = System.DateTime.Now.ToString("yyyyMMdd-HHmmss");
        File.Copy(GameplayScene, $".backups/SampleScene-{stamp}.unity", true);
        Debug.Log($"PlayerNetworkBuilder: backup da cena em .backups/SampleScene-{stamp}.unity");
    }

    private static void SetReference(Object target, string field, Object value)
    {
        if (target == null)
        {
            Debug.LogError($"PlayerNetworkBuilder: alvo nulo para o campo '{field}'.");
            return;
        }

        var property = new SerializedObject(target).FindProperty(field);
        if (property == null)
        {
            Debug.LogError($"PlayerNetworkBuilder: campo '{field}' nao existe em {target}.");
            return;
        }

        var so = property.serializedObject;
        property.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
