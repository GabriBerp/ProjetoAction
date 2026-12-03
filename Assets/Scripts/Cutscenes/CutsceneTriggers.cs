using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Liga os quatro roteiros aos acontecimentos do jogo:
//  - geladeira: todos os IcePuzzle da cena concluídos (a "última camada de gelo");
//  - fogão: CuboPuzzleManager do fogão concluído;
//  - sala do chefe: jogador perto do BossNavmesh (a arena é isolada no mundo);
//  - chefe derrotado: a Health do chefe morreu.
public class CutsceneTriggers : MonoBehaviour
{
    private static bool fridgePlayed;
    private static bool stovePlayed;
    private static bool bossIntroPlayed;
    private static bool bossDefeatPlayed;

    private IcePuzzle[] icePuzzles;
    private CuboPuzzleManager stove;
    private BossNavmesh boss;
    private Health bossHealth;
    private Transform player;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindAnyObjectByType<CutsceneTriggers>() != null) return;
        new GameObject("CutsceneTriggers").AddComponent<CutsceneTriggers>();
    }

    private void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        Resolve();
    }

    private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Recarregar o save não repete cenas já assistidas; entrar no jogo pelo menu repete.
        if (SaveLoader.Loading) return;

        fridgePlayed = false;
        stovePlayed = false;
        bossIntroPlayed = false;
        bossDefeatPlayed = false;
    }

    private void Resolve()
    {
        icePuzzles = FindObjectsByType<IcePuzzle>();

        var managers = FindObjectsByType<CuboPuzzleManager>();
        foreach (var manager in managers)
        {
            if (manager.GetComponent<LavaPuzzleShutdown>() == null) continue;
            stove = manager;
            break;
        }
        if (stove == null && managers.Length > 0) stove = managers[0];

        boss = FindAnyObjectByType<BossNavmesh>();
        if (boss != null) bossHealth = boss.GetComponent<Health>();

        var look = FindAnyObjectByType<PlayerLook>();
        if (look != null) player = look.transform;
    }

    private void OnEnable()
    {
        IcePuzzle.PuzzleCompleted += OnIcePuzzleCompleted;
        if (stove != null) stove.PuzzleCompleted += OnStoveCompleted;
        if (bossHealth != null) bossHealth.Died += OnBossDied;
    }

    private void OnDisable()
    {
        IcePuzzle.PuzzleCompleted -= OnIcePuzzleCompleted;
        if (stove != null) stove.PuzzleCompleted -= OnStoveCompleted;
        if (bossHealth != null) bossHealth.Died -= OnBossDied;
    }

    private void Update()
    {
        if (bossIntroPlayed || CutsceneDirector.IsPlaying) return;
        if (boss == null || player == null) return;

        // A porta de entrada ainda está fazendo o próprio fade/teleporte.
        if (TransitionDoor.Busy) return;

        Vector3 from = player.position;
        Vector3 to = boss.transform.position;
        from.y = 0f;
        to.y = 0f;

        if (Vector3.Distance(from, to) > 24f) return;

        bossIntroPlayed = true;
        CutsceneDirector.Ensure().Play(CutsceneScripts.BossRoom());
    }

    private void OnIcePuzzleCompleted(int puzzleId)
    {
        if (fridgePlayed) return;
        if (CutsceneDirector.IsPlaying) return;
        if (icePuzzles == null || icePuzzles.Length == 0) return;

        foreach (var puzzle in icePuzzles)
            if (puzzle != null && !puzzle.Completed) return;

        fridgePlayed = true;
        CutsceneDirector.Ensure().Play(CutsceneScripts.Fridge());
    }

    private void OnStoveCompleted()
    {
        if (stovePlayed) return;

        stovePlayed = true;
        StartCoroutine(PlayAfter(1f, CutsceneScripts.Stove()));
    }

    private void OnBossDied()
    {
        if (bossDefeatPlayed) return;

        bossDefeatPlayed = true;
        StartCoroutine(PlayAfter(1.4f, CutsceneScripts.BossDefeat()));
    }

    private IEnumerator PlayAfter(float delay, Cutscene cutscene)
    {
        yield return new WaitForSeconds(delay);
        if (CutsceneDirector.IsPlaying) yield break;
        CutsceneDirector.Ensure().Play(cutscene);
    }
}
