using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Mira unica do esconderijo: um raycast por frame escolhe o objeto em foco e
// entrega o [E]. Ser o unico que acende prompt garante um foco por vez.
// (Na Fase 2 vira o lado "dono" do jogador na rede: so o dono le a mira.)
public class DiegeticInteractor : MonoBehaviour
{
    [SerializeField] private float range = 2.2f;
    [SerializeField] private Key interactKey = Key.E;

    // Fonte unica da tecla: os prompts no mundo leem daqui, em vez de escrever "[E]" na mao.
    public static Key InteractKey { get; private set; } = Key.E;

    public static string FormatPrompt(string label) => $"[{InteractKey}] {label}";

    // Sem domain reload a tecla de uma sessao anterior sobreviveria para a proxima.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => InteractKey = Key.E;

    private DiegeticInteractable current;
    private float cooldown;

    private void Awake()
    {
        InteractKey = interactKey;
    }

    private void Update()
    {
        if (cooldown > 0f) cooldown -= Time.deltaTime;

        var found = FindTarget();
        if (found != current)
        {
            if (current != null) current.SetFocused(false);
            current = found;
            if (current != null) current.SetFocused(true);
        }

        if (current == null || !current.CanInteract || cooldown > 0f) return;
        if (Keyboard.current == null) return;
        if (!Keyboard.current[interactKey].wasPressedThisFrame) return;

        cooldown = 0.35f;   // impede dois disparos no mesmo toque
        current.Activate();
    }

    private void OnDisable()
    {
        if (current != null) current.SetFocused(false);
        current = null;
    }

    // Primeiro obstaculo que nao e corpo de jogador: a mira e a deste processo.
    private DiegeticInteractable FindTarget()
    {
        var cam = LocalPlayer.Camera;
        if (cam == null) return null;

        var ray = new Ray(cam.transform.position, cam.transform.forward);
        var hits = Physics.RaycastAll(ray, range, ~0, QueryTriggerInteraction.Ignore);
        if (hits.Length == 0) return null;

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        int playerLayer = LayerMask.NameToLayer("Player");

        foreach (var hit in hits)
        {
            var hitTransform = hit.collider.transform;
            if (hitTransform == transform || hitTransform.IsChildOf(transform)) continue;

            // O corpo do outro jogador nao pode tapar o que este esta mirando.
            if (playerLayer >= 0 && hit.collider.gameObject.layer == playerLayer) continue;

            return hit.collider.GetComponentInParent<DiegeticInteractable>();
        }

        return null;
    }
}
