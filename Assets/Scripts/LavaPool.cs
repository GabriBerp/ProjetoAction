using UnityEngine;

public class LavaPool : MonoBehaviour
{
    private AudioSource bubbling;

    private void OnEnable()
    {
        if (bubbling == null)
        {
            bubbling = gameObject.AddComponent<AudioSource>();
            bubbling.clip = Resources.Load<AudioClip>("GameplaySounds/Lava");
            bubbling.spatialBlend = 1f;
            bubbling.loop = true;
            bubbling.minDistance = 2f;
            bubbling.maxDistance = 18f;
            bubbling.volume = .42f;
        }
        bubbling.Play();
    }

    private void OnDisable()
    {
        if (bubbling != null) bubbling.Stop();
    }

    void OnTriggerEnter(Collider other)
    {
        var damageable = other.GetComponentInParent<IDamageable>();
        damageable?.ReceberDano(9999);
    }
}
