using UnityEngine;
using UnityEngine.Events;

// Liga um enigma ao PuzzleProgress. Coloque este componente no objeto do enigma
// e preencha flagId ("geladeira", "fogao"). Ele se conecta sozinho ao enigma que
// estiver no mesmo objeto (FogaoEnigma, IcePuzzle) e ao CuboPuzzleManager da cena.
// onComplete continua disponivel para efeitos extras pelo Inspector.
public class PuzzleFlagEmitter : MonoBehaviour
{
    [Tooltip("Flag global marcada quando o enigma termina: geladeira, fogao.")]
    [SerializeField] private string flagId;

    [Tooltip("Disparado uma unica vez, junto com a flag.")]
    public UnityEvent onComplete;

    private CuboPuzzleManager cuboManager;
    private FogaoEnigma fogao;
    private IcePuzzle gelo;
    private bool fired;

    public string FlagId => flagId;

    private void OnEnable()
    {
        Hook();
    }

    private void OnDisable()
    {
        Unhook();
    }

    private void Hook()
    {
        // So o manager do proprio objeto: buscar na cena inteira faria o enigma do
        // gelo tambem marcar a flag do fogao.
        if (cuboManager == null)
            cuboManager = GetComponent<CuboPuzzleManager>();
        if (cuboManager != null)
            cuboManager.PuzzleCompleted += Complete;

        if (fogao == null)
            fogao = GetComponent<FogaoEnigma>();
        if (fogao != null)
            fogao.Resolved += Complete;

        if (gelo == null)
            gelo = GetComponent<IcePuzzle>();
        if (gelo != null)
            gelo.onPuzzleCompleted.AddListener(Complete);
    }

    private void Unhook()
    {
        if (cuboManager != null)
            cuboManager.PuzzleCompleted -= Complete;
        if (fogao != null)
            fogao.Resolved -= Complete;
        if (gelo != null)
            gelo.onPuzzleCompleted.RemoveListener(Complete);
    }

    // Chamavel pelo Inspector (UnityEvent) ou pelo proprio enigma.
    public void Complete()
    {
        if (fired) return;
        fired = true;

        PuzzleProgress.Complete(flagId);
        onComplete?.Invoke();
    }

    public void SetFlagId(string value)
    {
        flagId = value;
    }
}
