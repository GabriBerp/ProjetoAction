using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Gera a cena do esconderijo (Fase 1 do plano single/multiplayer).
// A cena e resultado deste script: reconstruir sobrescreve edicoes manuais.
public static class HideoutSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string GameplayScene = "Assets/Scenes/SampleScene.unity";

    private static Material floorMat, wallMat, ceilingMat, woodMat, woodOldMat;
    private static Material ironMat, darkIronMat, rustMat, glassMat;
    private static int playerLayer = -1;

    [MenuItem("ProjetoAction/Fase 1/Construir Esconderijo (MainMenu)")]
    public static void Build()
    {
        LoadMaterials();
        playerLayer = LayerMask.NameToLayer("Player");

        // A cena e regravada no lugar: abrir uma copia e salvar por cima da cena aberta
        // e recusado pelo Unity ("Overwriting the same path as another open scene").
        var scene = PrepareScene();
        SceneManager.SetActiveScene(scene);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.12f, 0.10f, 0.09f);

        var root = new GameObject("ESCONDERIJO").transform;
        var room = root.gameObject.AddComponent<MenuRoom>();

        BuildRoom(root);
        var bench = BuildBench(root);
        BuildLamps(root);

        var statue = HideoutProps.Statue(bench, ironMat, woodOldMat);
        var radio = HideoutProps.Radio(bench, ironMat, darkIronMat, rustMat, glassMat);
        var panel = HideoutProps.Panel(bench, darkIronMat, ironMat, rustMat, glassMat);

        UnityEventTools.AddVoidPersistentListener(statue.Interactable.onActivated, room.BeginSinglePlayer);

        // Radio hospeda a sala; painel entra na sala anunciada na LAN.
        HideoutNetworkWiring.Wire(root, room, radio, panel);

        BuildPlayer(root);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
        {
            Debug.LogError($"HideoutSceneBuilder: falhou ao salvar {ScenePath}.");
            return;
        }

        EnsureInBuildSettings();
        AssetDatabase.Refresh();
        Debug.Log($"Esconderijo gerado em {ScenePath} (3 objetos diegeticos, singleplayer ligado).");
    }

    private static void BuildRoom(Transform root)
    {
        var floor = HideoutProps.Box(root, "Piso", new Vector3(0f, -0.05f, 0f), new Vector3(4.2f, 0.1f, 3.4f),
            floorMat, true);
        floor.tag = "Ground";

        HideoutProps.Box(root, "Teto", new Vector3(0f, 1.85f, 0f), new Vector3(4.2f, 0.1f, 3.4f), ceilingMat, true);
        HideoutProps.Box(root, "Parede_Fundo", new Vector3(0f, 0.9f, 1.7f), new Vector3(4.2f, 1.8f, 0.1f), wallMat, true);
        HideoutProps.Box(root, "Parede_Frente", new Vector3(0f, 0.9f, -1.7f), new Vector3(4.2f, 1.8f, 0.1f), wallMat, true);
        HideoutProps.Box(root, "Parede_Esquerda", new Vector3(-2.1f, 0.9f, 0f), new Vector3(0.1f, 1.8f, 3.4f), wallMat, true);
        HideoutProps.Box(root, "Parede_Direita", new Vector3(2.1f, 0.9f, 0f), new Vector3(0.1f, 1.8f, 3.4f), wallMat, true);

        HideoutProps.Point(root, "Luz_Sala", new Vector3(0f, 1.45f, -0.2f), new Color(1f, 0.86f, 0.68f), 6f, 1.25f);

        // Chao de terra batida no canto: ancora o esconderijo como toca de rato.
        HideoutProps.Box(root, "Monte_Terra", new Vector3(-1.55f, 0.03f, -1.1f), new Vector3(0.9f, 0.06f, 0.8f),
            woodOldMat);
    }

    // A bancada e o chao dos tres objetos: a superficie de cima fica na altura 0 deles.
    private static Transform BuildBench(Transform root)
    {
        var bench = new GameObject("Bancada").transform;
        bench.SetParent(root, false);
        bench.localPosition = new Vector3(0f, 0.26f, 1.15f);

        HideoutProps.Box(bench, "Tampo", new Vector3(0f, -0.03f, 0f), new Vector3(2.4f, 0.06f, 0.7f), woodMat, true)
            .tag = "Ground";

        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            HideoutProps.Box(bench, $"Pe_{x}_{z}", new Vector3(0.96f * x, -0.16f, 0.26f * z),
                new Vector3(0.06f, 0.20f, 0.06f), woodOldMat, true);

        return bench;
    }

    private static void BuildLamps(Transform root)
    {
        HideoutProps.Primitive(root, "Fio_Lampada", PrimitiveType.Cylinder, new Vector3(0f, 1.6f, 1.15f),
            new Vector3(0.006f, 0.13f, 0.006f), rustMat);

        HideoutProps.Primitive(root, "Lampada", PrimitiveType.Sphere, new Vector3(0f, 1.34f, 1.15f),
            new Vector3(0.06f, 0.06f, 0.06f), glassMat);

        HideoutProps.Point(root, "Luz_Bancada", new Vector3(0f, 1.32f, 1.15f), new Color(1f, 0.8f, 0.55f), 2.2f, 2.1f);
    }

    private static void BuildPlayer(Transform root)
    {
        var player = new GameObject("Jogador");
        player.transform.SetParent(root, false);
        player.transform.localPosition = new Vector3(0f, 0.02f, -0.55f);
        if (playerLayer >= 0) player.layer = playerLayer;

        var body = player.AddComponent<Rigidbody>();
        body.mass = 1f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.Continuous;
        body.constraints = RigidbodyConstraints.FreezeRotation;

        // Mesma capsula do jogador da cozinha (deitada no eixo Z, como um rato).
        var capsule = player.AddComponent<CapsuleCollider>();
        capsule.radius = 0.16f;
        capsule.height = 0.8f;
        capsule.direction = 2;
        capsule.center = new Vector3(0f, 0.16f, 0.08f);

        var eyes = new GameObject("Olhos").transform;
        eyes.SetParent(player.transform, false);
        eyes.localPosition = new Vector3(0f, 0.30f, 0.06f);

        var look = player.AddComponent<PlayerLook>();
        SetReference(look, "cameraRoot", eyes);

        player.AddComponent<PlayerMoveInput>();
        player.AddComponent<DiegeticInteractor>();
        var motor = player.AddComponent<CharacterMotor>();
        SetFloat(motor, "baseSpeed", 2.4f);
        SetFloat(motor, "runMultiplier", 1.5f);
        SetFloat(motor, "jumpForce", 3.4f);
        SetFloat(motor, "airJumpForce", 3.2f);
        SetInt(motor, "maxAirJumps", 1);

        var cameraGo = new GameObject("Camera");
        cameraGo.transform.SetParent(eyes, false);
        cameraGo.tag = "MainCamera";

        var cam = cameraGo.AddComponent<Camera>();
        cam.fieldOfView = 65f;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 50f;
        if (playerLayer >= 0) cam.cullingMask = ~(1 << playerLayer);

        cameraGo.AddComponent<AudioListener>();
    }

    private static Scene PrepareScene()
    {
        var existing = SceneManager.GetSceneByPath(ScenePath);
        if (existing.IsValid() && existing.isLoaded)
        {
            foreach (var root in existing.GetRootGameObjects()) Object.DestroyImmediate(root);
            return existing;
        }

        CloseScratchScenes();

        bool hasAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
        return hasAsset
            ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    private static void CloseScratchScenes()
    {
        if (SceneManager.sceneCount <= 1) return;

        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var open = SceneManager.GetSceneAt(i);
            if (!open.isLoaded || !string.IsNullOrEmpty(open.path)) continue;
            EditorSceneManager.CloseScene(open, true);
        }
    }

    private static void EnsureInBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        scenes.RemoveAll(s => s.path == ScenePath);
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));

        if (!scenes.Any(s => s.path == GameplayScene))
            scenes.Add(new EditorBuildSettingsScene(GameplayScene, true));

        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();

        Debug.Log($"Build Settings: {string.Join(", ", EditorBuildSettings.scenes.Select(s => s.path))}");
    }

    private static void LoadMaterials()
    {
        floorMat = Load("Floor");
        wallMat = Load("WallWood");
        ceilingMat = Load("WoodOld");
        woodMat = Load("Wood");
        woodOldMat = Load("WoodOld");
        ironMat = Load("Iron");
        darkIronMat = Load("DarkIron");
        rustMat = Load("Rust");
        glassMat = Load("BlackGlass");
    }

    private static Material Load(string name)
    {
        var path = $"Assets/Materials/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) Debug.LogWarning($"HideoutSceneBuilder: material '{path}' nao encontrado.");
        return material;
    }

    private static void SetReference(Object target, string field, Object value)
    {
        var property = new SerializedObject(target).FindProperty(field);
        if (property == null)
        {
            Debug.LogError($"HideoutSceneBuilder: campo '{field}' nao existe em {target}.");
            return;
        }

        var so = property.serializedObject;
        property.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetFloat(Object target, string field, float value)
    {
        var property = new SerializedObject(target).FindProperty(field);
        if (property == null) return;

        var so = property.serializedObject;
        property.floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetInt(Object target, string field, int value)
    {
        var property = new SerializedObject(target).FindProperty(field);
        if (property == null) return;

        var so = property.serializedObject;
        property.intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
