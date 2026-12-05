using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class PlayerHand : MonoBehaviour
{
    [Header("ReferÃªncias")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Transform holdPoint; // filho da cÃ¢mera, na frente dela
    [SerializeField] private Backpack backpack;
    [Tooltip("Vazio = procura no proprio objeto ou nos pais.")]
    [SerializeField] private Health health;
    [SerializeField] private Defense defense;

    [Header("ConfiguraÃ§Ã£o")]
    [SerializeField] private float pickupRange = 3f;
    [SerializeField] private float throwForce = 10f;
    [SerializeField] private float maxThrowMultiplier = 10f;
    [SerializeField] private LayerMask pickupMask = ~0;

    private IPickable heldItem;
    private IUsable heldUsable;
    private IReloadable heldReloadable;
    private ISwingWeapon heldSwing;
    private IOwnedItem heldOwned;
    private SwingWeapon heldWeapon;

    public IPickable Held => heldItem;
    public Backpack Bag => backpack;

    // Item que o [E] pegaria agora (mirado, no alcance, mao vazia). Usado pelo prompt da UI.
    public IPickable LookTarget { get; private set; }

    public event Action ItemUsed;
    public event Action ItemSwung;
    public event Action ItemTossed;
    // Disparado ao pegar, guardar, arremessar, ou quando a arma quebra. Argumento null = mao vazia.
    public event Action<IPickable> HeldChanged;

    private void Awake()
    {
        if (health == null) health = GetComponentInParent<Health>();
        if (defense == null) defense = GetComponentInParent<Defense>();
    }

    private void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        bool stunned = health != null && health.IsStunned;
        if (kb == null || mouse == null || DialogueDirector.PlayerBusy || SavePanel.IsOpen
            || SaveLoader.Loading || TransitionDoor.Busy || (health != null && health.IsDead))
        {
            LookTarget = null;
            if (defense != null) defense.StopBlock();
            return;
        }

        LookTarget = heldItem == null ? FindPickable() : null;

        var look = GetComponentInParent<PlayerLook>();
        if (!stunned && kb[Key.E].wasPressedThisFrame && heldItem == null
            && (look == null || NpcDialogue.FindInteractionTarget(look.transform, Key.E) == null))
            TryPickUp();

        if (kb[Key.Q].wasPressedThisFrame && heldItem != null)
            Throw();

        if (kb[Key.F].wasPressedThisFrame)
            ToggleBackpack();

        if (mouse.leftButton.wasPressedThisFrame && heldUsable != null && !stunned)
            UseHeld();

        UpdateBlock(stunned);

        if (kb[Key.R].wasPressedThisFrame && heldReloadable != null)
            heldReloadable.Reload();
    }

    private void UseHeld()
    {
        if (heldSwing == null)
        {
            var consumable = (heldItem as Component)?.GetComponent<Consumable>();
            heldUsable.Use();
            if (consumable != null && consumable.Consumed) ClearHeld();
            ItemUsed?.Invoke();
            return;
        }

        // A animacao so toca se a arma aceitou o golpe (cooldown, bloqueio e stun ficam na arma).
        if (!heldSwing.CanSwing) return;
        heldUsable.Use();
        ItemSwung?.Invoke();
    }

    // Segurar = bloqueia. O parry depende do instante em que o botao e APERTADO, por isso so
    // wasPressedThisFrame inicia o bloqueio: segurar o botao antes nao reinicia a janela.
    private void UpdateBlock(bool stunned)
    {
        if (defense == null) return;

        var button = Mouse.current.rightButton;
        if (stunned || heldSwing == null || !button.isPressed)
        {
            defense.StopBlock();
            return;
        }

        if (button.wasPressedThisFrame && !heldSwing.IsSwinging)
            defense.TryStartBlock();
    }

    // Mesma checagem do pickup, separada para o prompt da UI poder consultar todo frame.
    private IPickable FindPickable()
    {
        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);

        if (!Physics.Raycast(ray, out RaycastHit hit, pickupRange, pickupMask,
                             QueryTriggerInteraction.Ignore))
            return null;

        var pickable = hit.collider.GetComponentInParent<IPickable>();
        return pickable == null || pickable.IsHeld ? null : pickable;
    }

    private void TryPickUp()
    {
        var pickable = FindPickable();
        if (pickable == null) return;

        pickable.PickUp(holdPoint);
        SetHeld(pickable);
        FeedbackBus.Raise(FeedbackCue.Pickup, transform.position);
    }

    private void ToggleBackpack()
    {
        if (backpack == null) return;

        if (heldItem != null)
        {
            // Com item na mÃ£o: guarda (sÃ³ se a bolsa tiver espaÃ§o)
            if (backpack.TryStore(heldItem))
            {
                ClearHeld();
                FeedbackBus.Raise(FeedbackCue.Store, transform.position);
            }
            else if (backpack.IsFull)
                FeedbackBus.Raise(FeedbackCue.BagFull, transform.position);
        }
        else
        {
            // MÃ£o vazia: puxa o Ãºltimo item guardado
            if (backpack.TryRetrieve(out IPickable item))
            {
                item.PickUp(holdPoint);
                SetHeld(item);
                FeedbackBus.Raise(FeedbackCue.Retrieve, transform.position);
            }
            else
                FeedbackBus.Raise(FeedbackCue.BagEmpty, transform.position);
        }
    }

    private void Throw()
    {
        Rigidbody rb = (heldItem as Component)?.GetComponent<Rigidbody>();
        float mass = rb != null ? rb.mass : 1f;

        float multiplier = Mathf.Min(1f / Mathf.Max(mass, 0.0001f), maxThrowMultiplier);
        Vector3 force = cameraTransform.forward * (throwForce * multiplier);

        // Z vem do proprio item: qualquer coisa seguravel tem dano de arremesso.
        var component = heldItem as Component;
        int throwDamage = component != null && component.TryGetComponent(out Pickable pickable)
            ? pickable.ThrowDamage
            : 0;

        heldItem.Drop(force);

        if (component != null)
        {
            var thrown = component.GetComponent<ThrownItem>();
            if (thrown == null) thrown = component.gameObject.AddComponent<ThrownItem>();
            thrown.Launch(throwDamage, health);
        }

        ClearHeld();
        ItemTossed?.Invoke();
        FeedbackPopups.Sound("Throw", transform.position);
    }

    private void SetHeld(IPickable pickable)
    {
        heldItem = pickable;
        heldUsable = (pickable as Component)?.GetComponent<IUsable>();
        heldReloadable = (pickable as Component)?.GetComponent<IReloadable>();
        heldSwing = (pickable as Component)?.GetComponent<ISwingWeapon>();
        heldWeapon = (pickable as Component)?.GetComponent<SwingWeapon>();
        if (heldWeapon != null) heldWeapon.Broke += OnHeldWeaponBroke;

        heldOwned = (pickable as Component)?.GetComponent<IOwnedItem>();
        if (heldOwned != null) heldOwned.SetOwner(health, cameraTransform);

        // Sem isso o prompt ficaria 1 frame com o item que acabou de entrar na mao.
        LookTarget = null;
        HeldChanged?.Invoke(pickable);
    }

    // Save/load: pÃµe de volta na mÃ£o o item que estava na boca quando o jogo foi salvo.
    public void RestoreHeld(IPickable item)
    {
        if (item == null)
        {
            ClearHeld();
            return;
        }

        if (holdPoint == null)
        {
            Debug.LogWarning($"{name}: sem holdPoint, nÃ£o Ã© possÃ­vel restaurar o item da mÃ£o.", this);
            return;
        }

        item.PickUp(holdPoint);
        SetHeld(item);
    }

    private void ClearHeld()
    {
        if (heldWeapon != null) { heldWeapon.Broke -= OnHeldWeaponBroke; heldWeapon = null; }
        if (heldOwned != null) heldOwned.SetOwner(null, null);
        heldOwned = null;
        heldItem = null;
        heldUsable = null;
        heldReloadable = null;
        heldSwing = null;
        HeldChanged?.Invoke(null);
    }

    // A arma quebrou na mao: a referencia nao pode continuar apontando pra ela.
    private void OnHeldWeaponBroke(SwingWeapon weapon)
    {
        if (weapon != heldWeapon) return;
        ClearHeld();
    }
}
