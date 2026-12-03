using UnityEngine;

// Desativa uma lista de GameObjects quando o enigma dos cubos é concluído.
// Escuta os eventos do CuboPuzzleManager, sem mexer no próprio enigma.
public class CuboPuzzleDeactivator : MonoBehaviour
{
    [Tooltip("Vazio = usa o CuboPuzzleManager deste mesmo objeto.")]
    [SerializeField] private CuboPuzzleManager puzzle;
    [SerializeField] private GameObject[] targets;

    private bool done;

    private void Awake()
    {
        if (puzzle == null) puzzle = GetComponent<CuboPuzzleManager>();
    }

    private void OnEnable()
    {
        if (puzzle == null) return;

        puzzle.PuzzleCompleted += Deactivate;
        puzzle.SolvedRestored += Deactivate;
    }

    private void OnDisable()
    {
        if (puzzle == null) return;

        puzzle.PuzzleCompleted -= Deactivate;
        puzzle.SolvedRestored -= Deactivate;
    }

    // Cobre o caso de o enigma já estar resolvido quando a cena carrega.
    private void Start()
    {
        if (puzzle != null && puzzle.IsSolved) Deactivate();
    }

    public void Deactivate()
    {
        if (done) return;
        done = true;

        foreach (var t in targets)
            if (t != null) t.SetActive(false);
    }
}