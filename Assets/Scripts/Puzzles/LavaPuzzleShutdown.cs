using UnityEngine;

// Desliga as particulas de lava (LavaMini/LavaGrande) quando o enigma dos cubos
// da AREA_FOGAO e concluido. Escuta os eventos do CuboPuzzleManager, sem mexer
// no proprio enigma.
[RequireComponent(typeof(CuboPuzzleManager))]
public class LavaPuzzleShutdown : MonoBehaviour
{
    [Tooltip("Emissoes de lava desligadas ao concluir o enigma. Vazio = todas as do objeto.")]
    [SerializeField] private EmissaoIntermitente[] emissoes;

    private CuboPuzzleManager puzzle;
    private bool desligado;

    private void Awake()
    {
        puzzle = GetComponent<CuboPuzzleManager>();

        if (emissoes == null || emissoes.Length == 0)
            emissoes = GetComponentsInChildren<EmissaoIntermitente>(true);
    }

    private void OnEnable()
    {
        if (puzzle == null) puzzle = GetComponent<CuboPuzzleManager>();
        if (puzzle == null) return;

        puzzle.PuzzleCompleted += Desligar;
        puzzle.SolvedRestored += Desligar;
    }

    private void OnDisable()
    {
        if (puzzle == null) return;

        puzzle.PuzzleCompleted -= Desligar;
        puzzle.SolvedRestored -= Desligar;
    }

    private void Start()
    {
        // Cobre o caso de o enigma ja estar concluido quando a cena carrega.
        if (puzzle != null && puzzle.IsSolved) Desligar();
    }

    // Para de emitir e apaga as particulas existentes de todas as lavas vinculadas.
    public void Desligar()
    {
        if (desligado) return;
        desligado = true;

        if (emissoes == null) return;

        foreach (var emissao in emissoes)
            if (emissao != null) emissao.PararDefinitivamente();
    }
}
