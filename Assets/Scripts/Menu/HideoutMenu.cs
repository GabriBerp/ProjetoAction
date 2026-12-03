using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Dono do esconderijo. Não desenha nada na tela: só reage aos objetos físicos.
// O rato do meio leva ao canto das skins; o X de tábuas fecha o jogo.
public class HideoutMenu : MonoBehaviour
{
    [SerializeField] private MenuCamera cameraRig;
    [SerializeField] private string gameScene = "SampleScene";
    [SerializeField] private Material[] skins;
    [SerializeField] private Transform[] skinAnchors;
    [SerializeField] private float ringRadius = 0.085f;

    private LineRenderer[] rings;
    private bool skinView;
    private bool busy;

    public bool AcceptsPointer => !busy && cameraRig != null && !cameraRig.Moving;

    public void Init(MenuCamera rig, string scene, Material[] skinMaterials, Transform[] anchors)
    {
        cameraRig = rig;
        gameScene = scene;
        skins = skinMaterials;
        skinAnchors = anchors;
    }

    private void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Start()
    {
        BuildRings();

        int current = RatSkinLibrary.SelectedIndex;
        SelectSkin(current >= 0 && current < skins.Length ? current : 0);
        RefreshAvailability();
    }

    public void Handle(MenuButton button)
    {
        if (busy) return;

        switch (button.Command)
        {
            case MenuCommand.Play:
                if (!skinView)
                {
                    skinView = true;
                    cameraRig.MoveTo(true);
                    RefreshAvailability();
                }
                break;

            case MenuCommand.Back:
                if (skinView)
                {
                    skinView = false;
                    cameraRig.MoveTo(false);
                    RefreshAvailability();
                }
                break;

            case MenuCommand.Skin:
                SelectSkin(button.SkinIndex);
                break;

            case MenuCommand.EnterGame:
                StartCoroutine(EnterGame());
                break;

            case MenuCommand.Exit:
                Quit();
                break;
        }
    }

    // O rato de jogar só responde no canto principal; skins e VOLTAR, só no canto das skins.
    private void RefreshAvailability()
    {
        foreach (var button in FindObjectsByType<MenuButton>(FindObjectsInactive.Include))
        {
            bool available = button.Command switch
            {
                MenuCommand.Play => !skinView,
                MenuCommand.Skin => skinView,
                MenuCommand.Back => skinView,
                MenuCommand.EnterGame => skinView,
                _ => true
            };

            button.SetAvailable(available);
        }
    }

    // A escolha vive em RatSkinLibrary (static): o PlayerSkin da partida lê daqui.
    private void SelectSkin(int index)
    {
        if (skins == null || index < 0 || index >= skins.Length || skins[index] == null) return;

        RatSkinLibrary.Select(index, skins[index]);

        if (rings == null) return;
        for (int i = 0; i < rings.Length; i++)
            if (rings[i] != null) rings[i].enabled = i == index;
    }

    private void BuildRings()
    {
        if (skinAnchors == null) return;

        rings = new LineRenderer[skinAnchors.Length];
        var shader = Shader.Find("Sprites/Default");

        for (int i = 0; i < skinAnchors.Length; i++)
        {
            var anchor = skinAnchors[i];
            if (anchor == null) continue;

            var ringObject = new GameObject("AnelSelecao");
            ringObject.transform.SetParent(anchor, false);
            ringObject.transform.localPosition = new Vector3(0f, 0.004f, 0f);

            var ring = ringObject.AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.widthMultiplier = 0.006f;
            ring.numCapVertices = 2;
            ring.positionCount = 40;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;

            for (int p = 0; p < ring.positionCount; p++)
            {
                float angle = p / (float)ring.positionCount * Mathf.PI * 2f;
                ring.SetPosition(p, new Vector3(Mathf.Cos(angle) * ringRadius, 0f, Mathf.Sin(angle) * ringRadius));
            }

            if (shader != null)
            {
                var material = new Material(shader) { color = new Color(1f, 0.85f, 0.45f) };
                ring.material = material;
            }

            ring.enabled = false;
            rings[i] = ring;
        }
    }

    private IEnumerator EnterGame()
    {
        busy = true;
        yield return ScreenFader.Instance.FadeTo(1f, 0.7f);
        SceneManager.LoadScene(gameScene);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
