using UnityEngine;

public class PuzzleGroupDeactivator : MonoBehaviour
{
    [SerializeField] private IcePuzzle[] puzzles;
    [SerializeField] private GameObject[] targets;

    private bool done;

    private void OnEnable()
    {
        foreach (var p in puzzles)
        {
            p.onPuzzleCompleted.AddListener(Check);
            p.CompletionRestored += Check;
        }
        Check();
    }

    private void OnDisable()
    {
        foreach (var p in puzzles)
        {
            p.onPuzzleCompleted.RemoveListener(Check);
            p.CompletionRestored -= Check;
        }
    }

    public void Check()
    {
        if (done || puzzles.Length == 0) return;

        foreach (var p in puzzles)
            if (!p.Completed) return;

        done = true;
        foreach (var t in targets) t.SetActive(false);
    }
}
