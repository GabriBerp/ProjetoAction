using UnityEngine;

public class DoorPuzzle : MonoBehaviour
{
    [SerializeField] private bool startsOpened = false;
    private Animator animator;

    // Estado lógico da porta: o save precisa saber se ela já foi aberta.
    public bool IsOpened { get; private set; }

    void Awake()
    {
        animator = GetComponent<Animator>();
        if (startsOpened)
            Change();
    }

    public void Change()
    {
        if (animator != null)
            animator.SetTrigger("changed");

        IsOpened = !IsOpened;
    }

    // Save/load: leva a porta ao estado salvo sem alternar por engano.
    public void RestoreOpened(bool opened)
    {
        if (opened == IsOpened) return;
        Change();
    }
}
