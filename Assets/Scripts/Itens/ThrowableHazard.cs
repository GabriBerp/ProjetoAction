using UnityEngine;
using System.Collections.Generic;

public class ThrowableHazard : MonoBehaviour
{
    [SerializeField] private bool candle;
    [SerializeField] private float radius = 3f;
    private bool armed;
    private float launchTime;
    public bool Armed => armed;
    public void Arm()
    {
        if (armed) return;
        armed = true;
        launchTime = Time.time;
        candle |= name.StartsWith("Vela");
        HazardVisuals.Particles(transform.position, 0.2f, candle ? 15f : 5f, false, transform);
        if (!candle) Invoke(nameof(Explode), 5f);
        else Invoke(nameof(Expire), 20f);
    }
    private void OnCollisionEnter(Collision collision)
    {
        if (!armed || !candle || Time.time < launchTime + 0.08f) return;
        foreach (var contact in collision.contacts)
        {
            if (contact.normal.y < 0.45f) continue;
            var zone = new GameObject("CandleFire");
            zone.transform.position = contact.point;
            zone.AddComponent<FireZone>().Initialize(radius);
            armed = false;
            Destroy(gameObject);
            return;
        }
    }
    private void Expire() => Destroy(gameObject);
    private void Explode()
    {
        HazardVisuals.Burst(transform.position, radius);
        HazardVisuals.Damage(transform.position, radius, 65);
        Destroy(gameObject);
    }
}

public static class HazardVisuals
{
    public static void Damage(Vector3 center, float radius, int amount)
    {
        var seen = new HashSet<Health>();
        foreach (var col in Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore))
        {
            var health = col.GetComponentInParent<Health>();
            if (health != null && seen.Add(health)) health.ReceberDano(amount);
        }
    }
    public static void Burst(Vector3 center, float radius)
    {
        FeedbackPopups.Sound("Blast", center);
        Particles(center, radius, 1.3f, true);
        foreach (var camera in Object.FindObjectsByType<CameraEffects>(FindObjectsSortMode.None))
            camera.Blast(center, radius * 3f);
    }
    public static void Particles(Vector3 center, float radius, float duration, bool burst, Transform parent = null)
    {
        var go = new GameObject("HazardParticles");
        go.transform.position = center;
        if (parent != null) go.transform.SetParent(parent, true);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = duration;
        main.loop = false;
        main.startLifetime = burst ? 0.6f : 0.8f;
        main.startSpeed = burst ? radius * 2f : 0.5f;
        main.startSize = Mathf.Max(0.08f, radius * 0.18f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f,0.2f,0.02f), new Color(1f,0.85f,0.15f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var shape = ps.shape;
        shape.shapeType = burst ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Circle;
        if (!burst) shape.rotation = new Vector3(-90f, 0f, 0f);
        shape.radius = burst ? 0.1f : radius;
        var emission = ps.emission;
        emission.rateOverTime = burst ? 0 : 35;
        if (burst) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 90) });
        ps.Play();
        Object.Destroy(go, duration + 1f);
    }
}

