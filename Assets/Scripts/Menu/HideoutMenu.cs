using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Controla os objetos interativos do esconderijo e o título da tela principal.
// O rato do meio leva ao canto das skins; o X de tábuas fecha o jogo.
public class HideoutMenu : MonoBehaviour
{
    [SerializeField] private MenuCamera cameraRig;
    [SerializeField] private string gameScene = "SampleScene";
    [SerializeField] private Material[] skins;
    [SerializeField] private Transform[] skinAnchors;
    [SerializeField] private float ringRadius = 0.085f;

    private LineRenderer[] rings;
    private Canvas titleCanvas;
    private bool skinView;
    private bool busy;

    public bool AcceptsPointer => !busy && !SavePanel.IsOpen && !SaveLoader.Loading
        && cameraRig != null && !cameraRig.Moving;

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
        BuildTitle();
        BuildRings();
        FindAnyObjectByType<AccessibilityOptions>().BuildCorner(this, cameraRig);
        RatSkinLibrary.SetCatalog(skins);
        if (SaveSystem.HasSave) BuildContinueButton();

        int current = RatSkinLibrary.SelectedIndex;
        SelectSkin(current >= 0 && current < skins.Length ? current : 0);
        RefreshAvailability();
    }

    private void BuildTitle()
    {
        var logo = Resources.Load<Texture2D>("ScrapAndCheeseLogo");
        if (logo == null) return;

        var title = new GameObject("Scrap & Cheese", typeof(RectTransform), typeof(Canvas));
        title.transform.SetParent(transform, false);
        titleCanvas = title.GetComponent<Canvas>();
        titleCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        titleCanvas.sortingOrder = 5;

        var bounds = new GameObject("Área do título", typeof(RectTransform));
        var boundsRect = (RectTransform)bounds.transform;
        boundsRect.SetParent(title.transform, false);
        boundsRect.anchorMin = new Vector2(.33f, .75f);
        boundsRect.anchorMax = new Vector2(.67f, .94f);
        boundsRect.offsetMin = boundsRect.offsetMax = Vector2.zero;

        var artwork = new GameObject("Logo de sucata", typeof(RectTransform), typeof(UnityEngine.UI.RawImage));
        artwork.transform.SetParent(boundsRect, false);
        var image = artwork.GetComponent<UnityEngine.UI.RawImage>();
        image.texture = logo;
        image.raycastTarget = false;

        var aspect = artwork.AddComponent<UnityEngine.UI.AspectRatioFitter>();
        aspect.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
        aspect.aspectRatio = (float)logo.width / logo.height;
    }

    private void LateUpdate()
    {
        if (titleCanvas != null)
            titleCanvas.enabled = !skinView && !busy && !SavePanel.IsOpen && !SaveLoader.Loading
                && !AccessibilityOptions.IsOpen && cameraRig != null && !cameraRig.Moving;
    }

    public void Handle(MenuButton button)
    {
        if (!AcceptsPointer || !button.Available) return;
        FeedbackBus.Raise(FeedbackCue.MenuClick, button.transform.position);

        switch (button.Command)
        {
            case MenuCommand.Accessibility:
            case MenuCommand.AdjustOption:
            case MenuCommand.SaveOptions:
                FindAnyObjectByType<AccessibilityOptions>().Handle(button);
                RefreshAvailability();
                break;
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
                OfferTraining();
                break;

            case MenuCommand.Continue:
                SavePanel.OpenPanel();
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
                MenuCommand.Continue => !skinView,
                _ => true
            };

            if (button.Command == MenuCommand.Accessibility) available = !skinView;
            bool optionControl = button.Command == MenuCommand.AdjustOption || button.Command == MenuCommand.SaveOptions;
            button.SetAvailable(AccessibilityOptions.IsOpen ? optionControl : available && !optionControl);
        }
    }

    private void BuildContinueButton()
    {
        var plaque = new GameObject("BotaoContinuar");
        plaque.transform.SetParent(transform, false);
        plaque.transform.localPosition = new Vector3(0.25f, 0.43f, 0.55f);
        Vector3 facing = plaque.transform.position - cameraRig.transform.position;
        plaque.transform.rotation = Quaternion.LookRotation(facing);

        Transform anchor = transform.Find("Ajuste - Continuar");
        if (anchor != null)
        {
            plaque.transform.SetParent(anchor, false);
            plaque.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        var label = plaque.AddComponent<TextMesh>();
        label.text = "CONTINUAR";
        label.anchor = TextAnchor.MiddleCenter;
        label.fontSize = 64;
        label.characterSize = 0.038f;
        label.color = new Color(0.96f, 0.92f, 0.82f);

        var collider = plaque.AddComponent<BoxCollider>();
        collider.size = new Vector3(0.32f, 0.085f, 0.025f);
        plaque.AddComponent<MenuButton>().Init(this, MenuCommand.Continue, -1);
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

    private void OfferTraining()
    {
        busy = true;
        if (!Application.CanStreamedLevelBeLoaded(HideoutTraining.SceneName))
        {
            StartCoroutine(EnterGame(gameScene));
            return;
        }

        TrainingChoice.Show(transform, "Treinar antes de sair?",
            "O esconderijo de treino tem espaço para testar seus pulos, equipamentos e defesa.",
            "Ir ao treino", "Começar o jogo", accept =>
            {
                if (accept) HideoutTraining.GameScene = gameScene;
                StartCoroutine(EnterGame(accept ? HideoutTraining.SceneName : gameScene));
            });
    }

    private IEnumerator EnterGame(string destination)
    {
        yield return ScreenFader.Instance.FadeTo(1f, 0.7f);
        SceneManager.LoadScene(destination);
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
