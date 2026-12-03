using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Gera a cena do esconderijo inteira por código: menu ProjetoAction/Menu/Construir Esconderijo.
// A cena nasce aditiva para não fechar a SampleScene aberta (e não perder nada sem salvar).
public static class HideoutSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string GameScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("ProjetoAction/Menu/Construir Esconderijo")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

        var root = new GameObject("ESCONDERIJO");
        SceneManager.MoveGameObjectToScene(root, scene);

        HideoutProps.Build(root.transform);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.11f, 0.09f, 0.07f);

        var cameraObject = BuildCamera(root.transform);
        var camera = cameraObject.GetComponent<Camera>();

        var rig = cameraObject.AddComponent<MenuCamera>();
        rig.Init(HideoutLayout.MainCameraPosition,
            HideoutLayout.EulerFromTo(HideoutLayout.MainCameraPosition, HideoutLayout.MainCameraTarget),
            HideoutLayout.SkinCameraPosition,
            HideoutLayout.EulerFromTo(HideoutLayout.SkinCameraPosition, HideoutLayout.SkinCameraTarget));

        cameraObject.transform.position = HideoutLayout.MainCameraPosition;
        cameraObject.transform.rotation =
            Quaternion.Euler(HideoutLayout.EulerFromTo(HideoutLayout.MainCameraPosition, HideoutLayout.MainCameraTarget));

        var menu = root.AddComponent<HideoutMenu>();
        var buttons = HideoutButtons.Build(root.transform, menu);

        menu.Init(rig, HideoutLayout.GameScene, buttons.Materials, buttons.Anchors);

        var pointer = cameraObject.AddComponent<MenuPointer>();
        pointer.Init(camera, menu);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
        {
            Debug.LogError("[esconderijo] não foi possível salvar " + ScenePath);
            return;
        }

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true),
            new EditorBuildSettingsScene(GameScenePath, true)
        };

        bool otherSceneDirty = false;
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
        {
            var open = EditorSceneManager.GetSceneAt(i);
            if (open != scene && open.isDirty) otherSceneDirty = true;
        }

        if (otherSceneDirty)
        {
            EditorSceneManager.CloseScene(scene, true);
        }
        else
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        Debug.Log("[esconderijo] cena gerada em " + ScenePath);
    }

    private static GameObject BuildCamera(Transform parent)
    {
        var cameraObject = new GameObject("MenuCamera", typeof(Camera), typeof(AudioListener));
        cameraObject.transform.SetParent(parent, false);
        cameraObject.tag = "MainCamera";

        var camera = cameraObject.GetComponent<Camera>();
        camera.fieldOfView = 62f;
        camera.nearClipPlane = 0.02f;
        camera.farClipPlane = 20f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.035f, 0.026f, 0.018f);

        return cameraObject;
    }
}
