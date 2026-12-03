using UnityEngine;

public class PuzzleGroupDeactivator : MonoBehaviour
{
    [SerializeField] private IcePuzzle[] puzzles;
    [SerializeField] private GameObject[] targets;

    private bool done;

    private void OnEnable()
    {
        foreach (var p in puzzles) p.onPuzzleCompleted.AddListener(Check);
    }

    private void OnDisable()
    {
        foreach (var p in puzzles) p.onPuzzleCompleted.RemoveListener(Check);
    }

    // Cobre o load: RestoreRemaining() marca o puzzle como completo sem disparar o evento.
    private void Start() => Check();

    public void Check()
    {
        if (done || puzzles.Length == 0) return;

        foreach (var p in puzzles)
            if (!p.Completed) return;

        done = true;
        foreach (var t in targets) t.SetActive(false);
    }
}