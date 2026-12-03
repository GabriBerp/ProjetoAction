using UnityEngine;

// Rato de vitrine do esconderijo: entra na pose de idle e congela, como na RatSkinStation.
// Depois da pose, ajusta a escala para o rato ter sempre a mesma altura no menu.
public class RatStatue : MonoBehaviour
{
    [SerializeField] private float poseTime = 0.7f;
    [SerializeField] private float targetHeight = 0.34f;

    public void Init(float height) => targetHeight = height;

    private void Start()
    {
        var animator = GetComponentInChildren<Animator>(true);
        if (animator != null)
        {
            if (animator.runtimeAnimatorController == null)
            {
                animator.enabled = false;
            }
            else
            {
                animator.applyRootMotion = false;
                animator.speed = 1f;
                animator.Update(poseTime);
                animator.speed = 0f;
            }
        }

        FitHeight();
    }

    // A escala é medida na pose final: o pivô do modelo fica na base, então basta crescer.
    private void FitHeight()
    {
        if (targetHeight <= 0f) return;

        var renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);

        float worldHeight = bounds.size.y;
        float scaleY = transform.lossyScale.y;
        if (worldHeight <= 0.0001f || scaleY <= 0.0001f) return;

        float localHeight = worldHeight / scaleY;
        transform.localScale *= targetHeight / localHeight;
    }
}
