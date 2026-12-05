using UnityEngine;
using UnityEngine.Events;

public class IcePuzzle : MonoBehaviour
{
    [SerializeField] private IceCrystal[] crystals;
    public UnityEvent onPuzzleCompleted;   // ligue animações/portas pelo Inspector

    // Evento estático opcional, para outros scripts escutarem por código
    public static event System.Action<int> PuzzleCompleted;
    public event System.Action CompletionRestored;
    [SerializeField] private int puzzleId = 1;

    private int remaining;
    private bool completed;

    public int Remaining => remaining;
    public bool Completed => completed;

    // Save/load: cristais destruídos voltam desativados, então a contagem é reposta aqui.
    public void RestoreRemaining(int value)
    {
        remaining = Mathf.Max(0, value);
        completed = remaining <= 0;
        if (completed) CompletionRestored?.Invoke();
    }

    private void Awake()
    {
        remaining = crystals.Length;
        foreach (var c in crystals) c.Init(this);
    }

    public void NotifyCrystalBroken(IceCrystal crystal)
    {
        if (completed) return;
        remaining--;

        if (remaining <= 0)
        {
            completed = true;
            FeedbackBus.Raise(FeedbackCue.PuzzleCompleted, transform.position);
            onPuzzleCompleted?.Invoke();
            PuzzleCompleted?.Invoke(puzzleId);
        }
    }
}
