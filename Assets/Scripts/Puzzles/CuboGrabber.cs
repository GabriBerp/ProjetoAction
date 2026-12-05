
using UnityEngine;
using System;

public class CuboGrabber : MonoBehaviour
{
    [Header("Identificação")]
    [SerializeField] private MeshRenderer colorId;

    [Header("Encaixe")]
    [SerializeField] private Transform holdPoint;

    private Pickable heldItem;
    private int socketCode = -1;
    private static readonly int[] SocketToCube = { 0, 2, 3, 1, 9, 4, 8, 7, 5, 6 };
    private const string Symbols = "OX+=#@%&*?";

    private void Start()
    {
        int index = ReadIndex(name, "CubeGraber");
        if (index < 0) return;
        socketCode = SocketToCube[index];
        if (colorId != null) Mark(colorId, socketCode);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterCubeMarks()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= MarkCubes;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += MarkCubes;
    }

    private static void MarkCubes(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        foreach (var cube in FindObjectsByType<Pickable>(FindObjectsInactive.Include))
        {
            if (cube.gameObject.scene != scene) continue;
            int code = ReadIndex(cube.name, "ColorCube");
            if (code >= 0 && cube.GetComponentInChildren<MeshRenderer>(true) is MeshRenderer renderer)
                Mark(renderer, code);
        }
    }

    private static int ReadIndex(string objectName, string prefix)
    {
        if (objectName == prefix) return 0;
        if (objectName.Length == prefix.Length + 4
            && objectName.StartsWith(prefix + " (", StringComparison.Ordinal)
            && objectName[^1] == ')' && objectName[^2] >= '1' && objectName[^2] <= '9')
            return objectName[^2] - '0';
        return -1;
    }

    private static void Mark(MeshRenderer renderer, int code)
    {
        var bounds = renderer.bounds;
        var marker = new GameObject("Símbolo do cubo");
        marker.transform.position = bounds.center + Vector3.up * (bounds.extents.y * 1.4f);
        marker.transform.SetParent(renderer.transform, true);
        var label = marker.AddComponent<TextMesh>();
        label.text = Symbols[code].ToString();
        label.anchor = TextAnchor.MiddleCenter;
        label.fontSize = 64;
        label.characterSize = Mathf.Max(0.01f, bounds.size.y * 0.16f);
        marker.AddComponent<CubeSymbolBillboard>();
    }

    public Pickable Held => heldItem;

    public bool IsFilled => heldItem != null;

    public Transform HoldPoint => holdPoint;

    // Save/load: reencaixa um cubo que já estava neste suporte.
    public void RestoreDock(Pickable pickable)
    {
        if (pickable == null || heldItem == pickable) return;

        heldItem = pickable;
        pickable.Dock(this, holdPoint);
        StateChanged?.Invoke();
    }

    public event Action StateChanged;

    private void OnCollisionEnter(Collision collision)
    {
        if (heldItem != null)
            return;

        Pickable pickable =
            collision.collider.GetComponentInParent<Pickable>();

        if (pickable == null)
            return;

        TryDock(pickable);
    }

    private void TryDock(Pickable pickable)
    {
        if (pickable == null || pickable.IsHeld)
            return;

        if (pickable == heldItem)
            return;

        if (socketCode < 0 || ReadIndex(pickable.name, "ColorCube") != socketCode) return;

        heldItem = pickable;

        pickable.Dock(this, holdPoint);

        FeedbackBus.Raise(FeedbackCue.CubeDocked, transform.position);
        StateChanged?.Invoke();
    }

    public void Release(Pickable pickable)
    {
        if (heldItem != pickable)
            return;

        heldItem = null;

        StateChanged?.Invoke();
    }
}

internal sealed class CubeSymbolBillboard : MonoBehaviour
{
    private void LateUpdate()
    {
        var camera = Camera.main;
        if (camera != null) transform.rotation = camera.transform.rotation;
    }
}
