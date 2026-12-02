using UnityEngine;

public class DoorPuzzle : MonoBehaviour
{
    [SerializeField] private bool startsOpened = false;
    private Animator animator;

    void Awake()
    {
        animator = GetComponent<Animator>();
        if (startsOpened)
        {
            Change();
        }
    }

    public void Change()
    {
        animator.SetTrigger("changed");
    }
}
