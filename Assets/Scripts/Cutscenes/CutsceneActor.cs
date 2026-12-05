using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// Instância temporária do mesmo modelo de rato usado pelo jogador.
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

        var model = Resources.Load<GameObject>("CutsceneRat");
        if (model == null)
        {
            Debug.LogError("CutsceneRat (Rat.fbx) não foi encontrado.");
            return actor;
        }

        var rat = Instantiate(model, actor.visual);
        rat.transform.localPosition = Vector3.zero;
        rat.transform.localRotation = Quaternion.identity;
        var renderer = rat.GetComponentInChildren<SkinnedMeshRenderer>();
        if (renderer != null)
        {
            float scale = height / Mathf.Max(0.001f, renderer.bounds.size.y);
            rat.transform.localScale *= scale;
            rat.transform.position += Vector3.up * (position.y - renderer.bounds.min.y);
        }

        if (miautriota)
        {
            Part(actor.visual, PrimitiveType.Cube, new Vector3(0f, .96f * height, .12f * height),
                new Vector3(.42f, .11f, .34f) * height, MakeMaterial(color));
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

        MoveOnGround(direction.normalized * distance);
        Face(center);
        Hopping = false;
    }

    public IEnumerator Approach(Vector3 target)
    {
        Face(target);
        Vector3 direction = transform.forward;
        Hopping = true;
        for (float elapsed = 0f; elapsed < .8f; elapsed += Time.unscaledDeltaTime)
        {
            Vector3 delta = target - transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude <= Height * Height * 2.25f) break;
            MoveOnGround(direction * (Height * 1.7f * Time.unscaledDeltaTime));
            yield return null;
        }
        Hopping = false;
    }

    public void CarryFood()
    {
        Part(visual, PrimitiveType.Cube, new Vector3(.24f, .28f, .36f) * Height,
            new Vector3(.24f, .16f, .24f) * Height, MakeMaterial(new Color(1f, .63f, .15f)),
            Quaternion.Euler(16f, 24f, 0f));
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;

        if (Fleeing)
        {
            life += dt;
            MoveOnGround(fleeDirection * fleeSpeed * dt);
            if (life > 5f) Destroy(gameObject);
        }

        if (visual != null && (Hopping || Fleeing))
        {
            float bounce = Mathf.Abs(Mathf.Sin(Time.time * 6.5f + phase)) * Height * 0.22f;
            visual.localPosition = new Vector3(0f, bounce, 0f);
        }
        else if (visual != null) visual.localPosition = Vector3.zero;

        if (FacesTarget && faceTarget != null) Face(faceTarget.position);
    }

    private void MoveOnGround(Vector3 step)
    {
        Vector3 next = transform.position + step;
        float rise = Mathf.Max(0.1f, Height * 0.4f);
        if (Physics.Raycast(next + Vector3.up * rise, Vector3.down, out var hit,
                rise * 3f, ~0, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.5f)
            transform.position = hit.point;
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
