using UnityEngine;
using UnityEngine.Rendering;

// Personagem de cutscene montado em runtime com primitivas: a cena não tem ratos e
// Miautriotas "de verdade" em todo lugar, então o elenco é placeholder barato e
// descartável (mesma linha dos placeholders do projeto).
public class CutsceneActor : MonoBehaviour
{
    public CutsceneActorKind Kind;
    public float Height = 0.35f;
    public bool Hopping;
    public bool Fleeing;
    public bool FacesTarget;

    private Transform visual;
    private Transform faceTarget;
    private Vector3 fleeDirection;
    private float fleeSpeed;
    private float phase;
    private float life;

    public Vector3 HeadPoint => transform.position + Vector3.up * Height * 0.86f;

    public static CutsceneActor Create(CutsceneActorKind kind, Vector3 position, float height, bool miautriota, Color color)
    {
        var root = new GameObject("CutsceneActor_" + kind);
        root.transform.position = position;

        var actor = root.AddComponent<CutsceneActor>();
        actor.Kind = kind;
        actor.Height = height;
        actor.phase = Random.value * Mathf.PI * 2f;

        actor.visual = new GameObject("Visual").transform;
        actor.visual.SetParent(root.transform, false);

        var material = MakeMaterial(color);
        float h = height;

        if (!miautriota)
        {
            // Rato: corpo alongado, cabeça, orelhas, focinho e rabo.
            Part(actor.visual, PrimitiveType.Sphere, new Vector3(0f, 0.30f * h, 0f),
                new Vector3(0.60f * h, 0.48f * h, 1.00f * h), material);
            Part(actor.visual, PrimitiveType.Sphere, new Vector3(0f, 0.52f * h, 0.40f * h),
                new Vector3(0.42f * h, 0.40f * h, 0.44f * h), material);
            Part(actor.visual, PrimitiveType.Sphere, new Vector3(-0.13f * h, 0.68f * h, 0.34f * h),
                new Vector3(0.20f * h, 0.22f * h, 0.10f * h), material);
            Part(actor.visual, PrimitiveType.Sphere, new Vector3(0.13f * h, 0.68f * h, 0.34f * h),
                new Vector3(0.20f * h, 0.22f * h, 0.10f * h), material);
            Part(actor.visual, PrimitiveType.Sphere, new Vector3(0f, 0.45f * h, 0.60f * h),
                new Vector3(0.18f * h, 0.16f * h, 0.20f * h), MakeMaterial(Color.black));
            Part(actor.visual, PrimitiveType.Capsule, new Vector3(0f, 0.24f * h, -0.58f * h),
                new Vector3(0.07f * h, 0.30f * h, 0.07f * h), material, Quaternion.Euler(80f, 0f, 0f));
        }
        else
        {
            // Miautriota: mais alto, corpo escuro e quepe.
            Part(actor.visual, PrimitiveType.Capsule, new Vector3(0f, 0.38f * h, 0f),
                new Vector3(0.62f * h, 0.40f * h, 0.62f * h), material);
            Part(actor.visual, PrimitiveType.Sphere, new Vector3(0f, 0.78f * h, 0.04f * h),
                new Vector3(0.44f * h, 0.42f * h, 0.44f * h), material);
            Part(actor.visual, PrimitiveType.Sphere, new Vector3(-0.18f * h, 0.98f * h, 0f),
                new Vector3(0.16f * h, 0.20f * h, 0.10f * h), material);
            Part(actor.visual, PrimitiveType.Sphere, new Vector3(0.18f * h, 0.98f * h, 0f),
                new Vector3(0.16f * h, 0.20f * h, 0.10f * h), material);
            Part(actor.visual, PrimitiveType.Cube, new Vector3(0f, 1.02f * h, 0f),
                new Vector3(0.50f * h, 0.14f * h, 0.50f * h), MakeMaterial(new Color(0.16f, 0.18f, 0.22f)));
            Part(actor.visual, PrimitiveType.Capsule, new Vector3(0f, 0.20f * h, -0.40f * h),
                new Vector3(0.06f * h, 0.26f * h, 0.06f * h), material, Quaternion.Euler(70f, 0f, 0f));
        }

        return actor;
    }

    public void TransformTarget(Transform target)
    {
        faceTarget = target;
        FacesTarget = target != null;
    }

    public void Face(Vector3 point)
    {
        Vector3 direction = point - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }

    public void StartFlee(Vector3 awayFrom, float speed)
    {
        Vector3 direction = transform.position - awayFrom;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) direction = Random.insideUnitSphere;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector3.forward;

        fleeDirection = direction.normalized;
        fleeSpeed = speed;
        Fleeing = true;
        Hopping = true;
        FacesTarget = false;
        faceTarget = null;
    }

    public void StepAside(Vector3 center, float distance)
    {
        Vector3 direction = transform.position - center;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) direction = Random.insideUnitSphere;
        direction.y = 0f;

        transform.position += direction.normalized * distance;
        Face(center);
        Hopping = false;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;

        if (Fleeing)
        {
            life += dt;
            transform.position += fleeDirection * fleeSpeed * dt;
            if (life > 5f) Destroy(gameObject);
        }

        if (visual != null && (Hopping || Fleeing))
        {
            float bounce = Mathf.Abs(Mathf.Sin(Time.time * 6.5f + phase)) * Height * 0.22f;
            visual.localPosition = new Vector3(0f, bounce, 0f);
        }

        if (FacesTarget && faceTarget != null) Face(faceTarget.position);
    }

    public static Material MakeMaterial(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        var material = new Material(shader);
        material.name = "CutsceneActor";
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        return material;
    }

    private static Transform Part(Transform parent, PrimitiveType type, Vector3 localPosition, Vector3 localScale,
        Material material, Quaternion? rotation = null)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = "Parte";

        var collider = part.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
            Destroy(collider);
        }

        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        if (rotation.HasValue) part.transform.localRotation = rotation.Value;

        var renderer = part.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        return part.transform;
    }
}
