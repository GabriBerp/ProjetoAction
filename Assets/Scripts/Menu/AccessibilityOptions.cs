using Unity.Cinemachine;
using UnityEngine;

public sealed class AccessibilityOptions : MonoBehaviour
{
    public static float Sensitivity { get; private set; } = 1f;
    public static float Motion { get; private set; } = 1f;
    public static float TextScale { get; private set; } = 1f;

    private float volume;
    private float fov;
    private bool open;
    public static bool IsOpen { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        var root = new GameObject("Opções de acessibilidade");
        DontDestroyOnLoad(root);
        root.AddComponent<AccessibilityOptions>();
    }

    private void Awake()
    {
        volume = Mathf.Clamp01(PlayerPrefs.GetFloat("Options.Volume", 1f));
        Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("Options.Sensitivity", 1f), 0.25f, 2f);
        Motion = Mathf.Clamp01(PlayerPrefs.GetFloat("Options.Motion", 1f));
        TextScale = Mathf.Clamp(PlayerPrefs.GetFloat("Options.Text", 1f), 1f, 1.6f);
        fov = Mathf.Clamp(PlayerPrefs.GetFloat("Options.Fov", 60f), 50f, 90f);
        AudioListener.volume = volume;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        IsOpen = false;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        open = IsOpen = false;
        if (scene.name != "MainMenu") ApplyFov();
    }

    private void ApplyFov()
    {
        foreach (var camera in FindObjectsByType<CinemachineCamera>())
            camera.Lens.FieldOfView = fov;
    }

    private MenuCamera rig;
    private Transform corner;
    private readonly TextMesh[] values = new TextMesh[5];
    private readonly string[] labels = { "Volume", "Sensibilidade", "Campo de visão", "Movimento da câmera", "Tamanho do texto" };
    private Material wood;

    public void BuildCorner(HideoutMenu menu, MenuCamera cameraRig)
    {
        rig = cameraRig;
        var plank = GameObject.Find("TabuaA");
        wood = plank != null ? plank.GetComponentInChildren<Renderer>()?.sharedMaterial : null;
        var entry = Sign(menu.transform, "Acessibilidade", new Vector3(-0.26f, 0.55f, 0.54f),
            0.45f, menu, MenuCommand.Accessibility, 0);
        entry.transform.parent.rotation = Quaternion.LookRotation(entry.transform.position - new Vector3(.55f,.72f,-.72f));
        Transform anchor = menu.transform.Find("Ajuste - Acessibilidade");
        if (anchor != null)
        {
            Transform entryPlank = entry.transform.parent;
            entryPlank.SetParent(anchor, false);
            entryPlank.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        corner = new GameObject("Canto da acessibilidade").transform;
        corner.SetParent(menu.transform, false);
        corner.localPosition = new Vector3(.78f,.62f,.28f);
        corner.localRotation = Quaternion.Euler(0,90,0);
        for (int i=0; i<labels.Length; i++)
        {
            float y=.24f-i*.105f;
            values[i]=Sign(corner, labels[i], new Vector3(0,y,0), .49f, menu, MenuCommand.None, 0);
            Sign(corner, "−", new Vector3(-.30f,y,0), .08f, menu, MenuCommand.AdjustOption, i*2);
            Sign(corner, "+", new Vector3(.30f,y,0), .08f, menu, MenuCommand.AdjustOption, i*2+1);
        }
        Sign(corner,"Salvar e voltar",new Vector3(0,-.31f,0),.38f,menu,MenuCommand.SaveOptions,0);
        RefreshLabels();
        corner.gameObject.SetActive(false);
    }

    private TextMesh Sign(Transform parent, string caption, Vector3 pos, float width,
        HideoutMenu menu, MenuCommand command, int index)
    {
        var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plank.name = caption;
        plank.transform.SetParent(parent,false);
        plank.transform.localPosition = pos;
        plank.transform.localScale = new Vector3(width,.08f,.025f);
        if (wood != null) plank.GetComponent<Renderer>().sharedMaterial = wood;
        if (command != MenuCommand.None) plank.AddComponent<MenuButton>().Init(menu,command,index);
        var face = new GameObject("Letreiro");
        face.transform.SetParent(plank.transform,false);
        face.transform.localPosition = Vector3.back*.52f;
        face.transform.localScale = new Vector3(1f/width,12.5f,40f);
        var text = face.AddComponent<TextMesh>();
        text.anchor = TextAnchor.MiddleCenter;
        text.characterSize = .008f;
        text.fontSize = 48;
        text.text = caption;
        return text;
    }

    public void Handle(MenuButton button)
    {
        if (button.Command == MenuCommand.Accessibility)
        {
            open = IsOpen = true;
            corner.gameObject.SetActive(true);
            rig.MoveTo(corner.position - corner.forward*.94f,corner.rotation);
            return;
        }
        if (!open) return;
        if (button.Command == MenuCommand.SaveOptions)
        {
            PlayerPrefs.SetFloat("Options.Volume", volume);
            PlayerPrefs.SetFloat("Options.Sensitivity", Sensitivity);
            PlayerPrefs.SetFloat("Options.Fov", fov);
            PlayerPrefs.SetFloat("Options.Motion", Motion);
            PlayerPrefs.SetFloat("Options.Text", TextScale);
            PlayerPrefs.Save();
            open = IsOpen = false;
            rig.MoveTo(false);
            corner.gameObject.SetActive(false);
            return;
        }
        int direction = button.SkinIndex % 2 == 0 ? -1 : 1;
        switch (button.SkinIndex / 2)
        {
            case 0: volume = Mathf.Clamp01(volume + direction*.1f); AudioListener.volume=volume; break;
            case 1: Sensitivity=Mathf.Clamp(Sensitivity+direction*.25f,.25f,2f); break;
            case 2: fov=Mathf.Clamp(fov+direction*5f,50f,90f); break;
            case 3: Motion=Mathf.Clamp01(Motion+direction*.1f); break;
            case 4: TextScale=Mathf.Clamp(TextScale+direction*.1f,1f,1.6f); break;
        }
        RefreshLabels();
    }

    private void RefreshLabels()
    {
        float[] settings = {volume,Sensitivity,fov,Motion,TextScale};
        for(int i=0;i<settings.Length;i++) values[i].text = $"{labels[i]}  {settings[i]:0.##}";
    }
}