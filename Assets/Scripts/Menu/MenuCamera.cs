using UnityEngine;
using UnityEngine.InputSystem;

// Câmera presa num canto do esconderijo. Duas poses (toca principal e canto das skins)
// e um deslocamento sutil quando o mouse chega perto da borda da tela.
public class MenuCamera : MonoBehaviour
{
    [SerializeField] private Vector3 mainPosition;
    [SerializeField] private Vector3 mainEuler;
    [SerializeField] private Vector3 skinPosition;
    [SerializeField] private Vector3 skinEuler;

    [Header("Animação")]
    [SerializeField] private float transition = 1.15f;

    [Header("Parallax de borda")]
    [SerializeField] private float edgeStart = 0.6f;
    [SerializeField] private float travel = 0.1f;
    [SerializeField] private float rise = 0.06f;
    [SerializeField] private float smoothing = 5f;

    private Vector3 basePosition;
    private Quaternion baseRotation;
    private Vector3 fromPosition;
    private Quaternion fromRotation;
    private Vector3 toPosition;
    private Quaternion toRotation;
    private Vector3 offset;
    private float blend = 1f;

    public bool Moving => blend < 1f;

    public void Init(Vector3 mainPos, Vector3 mainAngles, Vector3 skinPos, Vector3 skinAngles)
    {
        mainPosition = mainPos;
        mainEuler = mainAngles;
        skinPosition = skinPos;
        skinEuler = skinAngles;
    }

    private void Start()
    {
        basePosition = mainPosition;
        baseRotation = Quaternion.Euler(mainEuler);
        Apply();
    }

    public void MoveTo(bool skinView)
    {
        MoveTo(skinView ? skinPosition : mainPosition, Quaternion.Euler(skinView ? skinEuler : mainEuler));
    }

    public void MoveTo(Vector3 position, Quaternion rotation)
    {
        fromPosition = basePosition;
        fromRotation = baseRotation;
        toPosition = position;
        toRotation = rotation;
        blend = 0f;
        offset = Vector3.zero;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;

        if (blend < 1f)
        {
            blend = Mathf.Clamp01(blend + dt / Mathf.Max(0.01f, transition));
            float t = Mathf.SmoothStep(0f, 1f, blend);
            basePosition = Vector3.Lerp(fromPosition, toPosition, t);
            baseRotation = Quaternion.Slerp(fromRotation, toRotation, t);
        }

        Vector3 wanted = Vector3.zero;
        if (blend >= 1f)
        {
            var mouse = Mouse.current;
            if (mouse != null && Screen.width > 0 && Screen.height > 0)
            {
                Vector2 point = mouse.position.ReadValue();
                float nx = Mathf.Clamp(point.x / Screen.width * 2f - 1f, -1f, 1f);
                float ny = Mathf.Clamp(point.y / Screen.height * 2f - 1f, -1f, 1f);

                if (Mathf.Abs(nx) > edgeStart)
                    wanted.x = Mathf.Sign(nx) * Mathf.InverseLerp(edgeStart, 1f, Mathf.Abs(nx)) * travel;

                if (ny > edgeStart)
                    wanted.y = Mathf.InverseLerp(edgeStart, 1f, ny) * rise;
            }
        }

        offset = Vector3.Lerp(offset, wanted, 1f - Mathf.Exp(-smoothing * dt));
        Apply();
    }

    private void Apply()
    {
        transform.position = basePosition + baseRotation * Vector3.right * offset.x + Vector3.up * offset.y;
        transform.rotation = baseRotation;
    }
}
