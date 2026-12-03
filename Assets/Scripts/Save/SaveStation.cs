using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Estação de registro na mesa da cozinha: um caderno físico com pena, tinteiro e vela.
// Interface diegética — olhar + [E] grava o jogo e carimba "REGISTRADO" no próprio caderno.
// [Tab] abre o painel dos últimos 5 registros (a única parte não-diegética do sistema).
public class SaveStation : MonoBehaviour
{
    [Header("Interação")]
    [SerializeField] private Key saveKey = Key.E;
    [SerializeField] private Key listKey = Key.Tab;
    [SerializeField] private float interactRange = 3.5f;

    [Header("Textos no mundo")]
    [SerializeField] private string savePrompt = "Registrar o progresso";
    [SerializeField] private string listPrompt = "Ver registros";

    private static readonly Color InkColor = new Color(0.93f, 0.88f, 0.74f);
    private static readonly Color PromptColor = new Color(0.95f, 0.95f, 0.9f);
    private static readonly Color StampColor = new Color(0.72f, 0.86f, 0.55f);

    private Transform prompt;
    private Transform listHint;
    private Transform stamp;
    private Transform pagePivot;
    private Light candle;
    private Transform view;
    private bool focused;
    private bool busy;

    private static Transform playerRoot;

    // ---------------------------------------------------------------- nascimento na cena

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        PlaceOnTable();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => playerRoot = null;

    private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode) => PlaceOnTable();

    // A mesa é o ponto de orientação central da cozinha. A estação nasce em cima dela, no
    // canto voltado para o lado aberto, sem precisar de nada montado no Inspector.
    private static void PlaceOnTable()
    {
        if (FindAnyObjectByType<PlayerLook>() == null) return;   // só na cena de jogo
        if (FindAnyObjectByType<SaveStation>() != null) return;

        var table = GameObject.Find("Mesa");
        if (table == null) return;

        Bounds bounds = new Bounds(table.transform.position, Vector3.one);
        bool hasBounds = false;
        foreach (var renderer in table.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled) continue;
            if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
            else bounds.Encapsulate(renderer.bounds);
        }

        if (!hasBounds) return;

        Vector3 spot = new Vector3(
            bounds.center.x,
            bounds.max.y + 0.01f,
            bounds.min.z + Mathf.Max(1.4f, bounds.size.z * 0.08f));

        var station = new GameObject("EstacaoDeRegistro");
        station.transform.position = spot;
        station.transform.rotation = Quaternion.identity;
        station.AddComponent<SaveStation>();

        Debug.Log($"Estacao de registro na mesa: {spot} (tampo em y = {bounds.max.y}).");
    }

    // ---------------------------------------------------------------- montagem

    private void Start()
    {
        BuildBook();
        BuildPrompt();
        BuildStamp();
    }

    private static Material MakeMaterial(Color color, float smoothness = 0.15f)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        var material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
        return material;
    }

    private static GameObject AddCube(Transform parent, string name, Vector3 localPosition, Vector3 scale, Material material)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = localPosition;
        cube.transform.localScale = scale;

        var collider = cube.GetComponent<Collider>();
        if (collider != null) Destroy(collider);

        cube.GetComponent<Renderer>().sharedMaterial = material;
        return cube;
    }

    private static GameObject AddCylinder(Transform parent, string name, Vector3 localPosition,
        Vector3 scale, Quaternion rotation, Material material)
    {
        var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = name;
        cylinder.transform.SetParent(parent, false);
        cylinder.transform.localPosition = localPosition;
        cylinder.transform.localScale = scale;
        cylinder.transform.localRotation = rotation;

        var collider = cylinder.GetComponent<Collider>();
        if (collider != null) Destroy(collider);

        cylinder.GetComponent<Renderer>().sharedMaterial = material;
        return cylinder;
    }

    private void BuildBook()
    {
        var leather = MakeMaterial(new Color(0.29f, 0.17f, 0.10f), 0.2f);
        var paper = MakeMaterial(new Color(0.90f, 0.85f, 0.71f), 0.05f);
        var ink = MakeMaterial(new Color(0.05f, 0.05f, 0.07f), 0.6f);
        var wax = MakeMaterial(new Color(0.92f, 0.89f, 0.78f), 0.1f);
        var metal = MakeMaterial(new Color(0.42f, 0.40f, 0.36f), 0.55f);

        // Capa + bloco de páginas
        AddCube(transform, "Capa", new Vector3(0f, 0.05f, 0f), new Vector3(1.35f, 0.10f, 0.95f), leather);
        AddCube(transform, "Paginas", new Vector3(0f, 0.115f, 0f), new Vector3(1.26f, 0.04f, 0.88f), paper);

        // Página que vira ao registrar (pivô na lombada)
        var pivot = new GameObject(" Dobradica");
        pivot.transform.SetParent(transform, false);
        pivot.transform.localPosition = new Vector3(-0.62f, 0.14f, 0f);
        pagePivot = pivot.transform;

        var flippingPage = AddCube(pagePivot, "PaginaVirada", new Vector3(0.62f, 0f, 0f),
            new Vector3(1.2f, 0.012f, 0.84f), paper);
        flippingPage.transform.localRotation = Quaternion.identity;

        // Tinteiro e pena
        AddCylinder(transform, "Tinteiro", new Vector3(0.86f, 0.09f, 0.28f),
            new Vector3(0.20f, 0.08f, 0.20f), Quaternion.identity, ink);
        AddCylinder(transform, "Pena", new Vector3(1.02f, 0.34f, 0.28f),
            new Vector3(0.025f, 0.28f, 0.025f), Quaternion.Euler(0f, 0f, -16f), paper);
        AddCube(transform, "PontaDaPena", new Vector3(0.94f, 0.58f, 0.28f),
            new Vector3(0.10f, 0.03f, 0.03f), metal).transform.localRotation = Quaternion.Euler(0f, 0f, -40f);

        // Vela acesa: a única luz local em cima da mesa.
        AddCylinder(transform, "Vela", new Vector3(-0.92f, 0.14f, 0.30f),
            new Vector3(0.16f, 0.14f, 0.16f), Quaternion.identity, wax);

        var flame = new GameObject("Chama");
        flame.transform.SetParent(transform, false);
        flame.transform.localPosition = new Vector3(-0.92f, 0.32f, 0.30f);

        candle = flame.AddComponent<Light>();
        candle.type = LightType.Point;
        candle.color = new Color(1f, 0.74f, 0.42f);
        candle.range = 3.2f;
        candle.intensity = 0.9f;
        candle.shadows = LightShadows.None;

        // Placa de identificação, sempre legível de cima da mesa.
        var title = DialogueFont.CreateWorldText("Titulo", transform, "REGISTRO DA TOCA", InkColor, 44f, 0.16f);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.overflowMode = TextOverflowModes.Overflow;
        title.rectTransform.sizeDelta = new Vector2(24f, 2f);
        title.ForceMeshUpdate();
        title.transform.localPosition = new Vector3(0f, 0.9f, 0f);

        // Colisor único da estação (trigger: não atrapalha o rato andar por cima do caderno).
        var box = gameObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 0.2f, 0f);
        box.size = new Vector3(2.0f, 0.8f, 1.4f);
    }

    private static TextMeshPro CreateLabel(string name, Transform parent, string content, Color color, float worldHeight)
    {
        var text = DialogueFont.CreateWorldText(name, parent, content, color, 44f, worldHeight);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.rectTransform.sizeDelta = new Vector2(24f, 2f);
        text.ForceMeshUpdate();

        float natural = text.bounds.size.y;
        if (natural > 0.0001f)
            text.transform.localScale = Vector3.one * (worldHeight / natural);

        return text;
    }

    private void BuildPrompt()
    {
        var save = CreateLabel("Prompt", transform, $"[{saveKey}] {savePrompt}", PromptColor, 0.17f);
        prompt = save.transform;
        prompt.localPosition = new Vector3(0f, 0.55f, 0f);
        prompt.gameObject.SetActive(false);

        var list = CreateLabel("PromptLista", transform, $"[{listKey}] {listPrompt}", new Color(0.72f, 0.70f, 0.62f), 0.15f);
        listHint = list.transform;
        listHint.localPosition = new Vector3(0f, 0.42f, 0f);
        listHint.gameObject.SetActive(false);
    }

    private void BuildStamp()
    {
        var text = CreateLabel("Carimbo", transform, "REGISTRADO", StampColor, 0.22f);
        stamp = text.transform;
        stamp.localPosition = new Vector3(0f, 0.28f, 0f);
        stamp.localRotation = Quaternion.Euler(-90f, 0f, 8f);
        stamp.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- interação

    private void Update()
    {
        if (SavePanel.IsOpen) { SetFocused(false); return; }
        if (SaveLoader.Loading) return;

        var cam = Camera.main;
        if (cam == null) return;

        view = cam.transform;

        bool looking = IsLookedAt(cam);
        SetFocused(looking);
        if (!looking) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard[saveKey].wasPressedThisFrame)
            Save();

        if (keyboard[listKey].wasPressedThisFrame)
            SavePanel.OpenPanel();
    }

    private void Save()
    {
        if (busy) return;

        busy = true;
        SaveSystem.SaveManual("Mesa da cozinha");

        if (candle != null) candle.intensity = 2.4f;
        StartCoroutine(StampRoutine());
    }

    private IEnumerator StampRoutine()
    {
        if (stamp != null)
        {
            stamp.gameObject.SetActive(true);
            stamp.localPosition = new Vector3(0f, 0.32f, 0f);
        }

        // Página vira, "carimba" e volta.
        float flip = 0f;
        for (; flip < 1f; flip += Time.deltaTime * 2.4f)
        {
            if (pagePivot != null)
                pagePivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -105f, flip));

            if (stamp != null)
                stamp.localPosition = new Vector3(0f, Mathf.Lerp(0.32f, 0.24f, flip), 0f);

            yield return null;
        }

        yield return new WaitForSeconds(0.9f);

        for (; flip > 0f; flip -= Time.deltaTime * 3.2f)
        {
            if (pagePivot != null)
                pagePivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -105f, Mathf.Max(0f, flip)));
            if (candle != null)
                candle.intensity = Mathf.Lerp(0.9f, 2.4f, Mathf.Max(0f, flip));
            yield return null;
        }

        if (pagePivot != null) pagePivot.localRotation = Quaternion.identity;
        if (candle != null) candle.intensity = 0.9f;
        if (stamp != null) stamp.gameObject.SetActive(false);

        busy = false;
    }

    private void LateUpdate()
    {
        if (view == null) return;

        FaceCamera(prompt);
        FaceCamera(listHint);
    }

    private static void FaceCamera(Transform target)
    {
        if (target == null || !target.gameObject.activeSelf) return;
        if (Camera.main == null) return;

        // O texto 3D do TMP lê para o lado -Z: o +Z aponta para trás do leitor.
        target.rotation = Quaternion.LookRotation(target.position - Camera.main.transform.position, Vector3.up);
    }

    private void SetFocused(bool value)
    {
        if (focused == value) return;

        focused = value;
        if (prompt != null) prompt.gameObject.SetActive(value);
        if (listHint != null) listHint.gameObject.SetActive(value);
    }

    private bool IsLookedAt(Camera cam)
    {
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        var hits = Physics.RaycastAll(ray, interactRange, ~0, QueryTriggerInteraction.Collide);
        if (hits.Length == 0) return false;

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        var player = PlayerRoot();
        foreach (var hit in hits)
        {
            var collider = hit.collider;
            if (collider == null) continue;
            if (player != null && collider.transform.IsChildOf(player)) continue;

            return collider.gameObject == gameObject || collider.transform.IsChildOf(transform);
        }

        return false;
    }

    private static Transform PlayerRoot()
    {
        if (playerRoot != null) return playerRoot;

        var look = FindAnyObjectByType<PlayerLook>();
        playerRoot = look != null ? look.transform : null;
        return playerRoot;
    }
}
