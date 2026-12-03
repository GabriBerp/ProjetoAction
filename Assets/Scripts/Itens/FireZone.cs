using UnityEngine;
public class FireZone : MonoBehaviour
{
    private float radius;
    public void Initialize(float size)
    {
        radius = size;
        HazardVisuals.Particles(transform.position, radius, 8f, false);
        InvokeRepeating(nameof(Tick), 1f, 1f);
        Destroy(gameObject, 8.05f);
    }
    private void Tick() => HazardVisuals.Damage(transform.position, radius, 3);
}
