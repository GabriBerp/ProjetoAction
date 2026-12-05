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
    private bool bossDefeatQueued;
    public static bool BossIntroCompleted => bossIntroPlayed;
    private Transform player;
    private TransitionDoor arenaEntrance;

    internal static bool WillStageBossDeath(Health health)
    {
        var triggers = FindAnyObjectByType<CutsceneTriggers>();
        return triggers != null && triggers.isActiveAndEnabled && triggers.bossHealth == health
            && !bossDefeatPlayed && !SaveLoader.Loading;
    }

    public static int CaptureMilestones() =>
        (fridgePlayed ? 1 : 0) | (stovePlayed ? 2 : 0)
        | (bossIntroPlayed ? 4 : 0) | (bossDefeatPlayed ? 8 : 0);

    public static void RestoreMilestones(int milestones)
    {
        if (milestones < 0)
        {
            var triggers = FindAnyObjectByType<CutsceneTriggers>();
            if (triggers == null) return;
            fridgePlayed = triggers.icePuzzles.Length > 0
                && System.Array.TrueForAll(triggers.icePuzzles, puzzle => puzzle == null || puzzle.Completed);
            stovePlayed = triggers.stove != null && triggers.stove.IsSolved;
            bossDefeatPlayed = triggers.bossHealth != null && triggers.bossHealth.IsDead;
            bossIntroPlayed = bossDefeatPlayed;
            return;
        }

        fridgePlayed = (milestones & 1) != 0;
        stovePlayed = (milestones & 2) != 0;
        bossIntroPlayed = (milestones & 4) != 0;
        bossDefeatPlayed = (milestones & 8) != 0;
        if (bossIntroPlayed && !bossDefeatPlayed)
            CutsceneDirector.Ensure().RestoreArenaSeal();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneBootstrap()
    {
        fridgePlayed = stovePlayed = bossIntroPlayed = bossDefeatPlayed = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Bootstrap();
    }

    private static void Bootstrap()
    {
        if (FindAnyObjectByType<PlayerLook>() == null) return;
        if (FindAnyObjectByType<CutsceneTriggers>() != null) return;
        new GameObject("CutsceneTriggers").AddComponent<CutsceneTriggers>();
    }

    private void Awake()
    {
        Resolve();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Recarregar o save não repete cenas já assistidas; entrar no jogo pelo menu repete.
        if (!SaveLoader.Loading && mode == LoadSceneMode.Single)
            fridgePlayed = stovePlayed = bossIntroPlayed = bossDefeatPlayed = false;

        Bootstrap();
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
        if (boss != null)
        {
            bossHealth = boss.GetComponent<Health>();
            arenaEntrance = CutsceneDirector.NearestDoor("chefao", boss.transform.position);
        }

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
        if (bossIntroPlayed || SaveLoader.Loading || DialogueDirector.PlayerBusy || SavePanel.IsOpen) return;
        if (bossHealth == null || bossHealth.IsDead) return;
        if (boss == null || player == null || arenaEntrance == null) return;

        // A porta de entrada ainda está fazendo o próprio fade/teleporte.
        if (TransitionDoor.Busy) return;

        Vector3 arrival = arenaEntrance.ArrivalPoint.position;
        if ((player.position - arrival).sqrMagnitude > 64f) return;
        if (Vector3.Dot(player.position - arenaEntrance.transform.position,
                boss.transform.position - arenaEntrance.transform.position) <= 0f) return;

        CutsceneDirector.Ensure().Play(CutsceneScripts.BossRoom(), () =>
        {
            bossIntroPlayed = true;
            SaveSystem.TryAutoSave("chefao", player.position);
        });
    }

    private void OnIcePuzzleCompleted(int puzzleId)
    {
        if (fridgePlayed) return;
        if (icePuzzles == null || icePuzzles.Length == 0) return;

        foreach (var puzzle in icePuzzles)
            if (puzzle != null && !puzzle.Completed) return;

        fridgePlayed = true;
        StartCoroutine(PlayAfter(0f, CutsceneScripts.Fridge()));
    }

    private void OnStoveCompleted()
    {
        if (stovePlayed) return;

        stovePlayed = true;
        StartCoroutine(PlayAfter(1f, CutsceneScripts.Stove()));
    }

    private void OnBossDied()
    {
        if (bossDefeatPlayed || bossDefeatQueued || SaveLoader.Loading) return;

        bossDefeatQueued = true;
        StartCoroutine(PlayBossDefeat());
    }

    private IEnumerator PlayBossDefeat()
    {
        // Deixa todos os ouvintes do golpe final processarem a morte antes do primeiro plano.
        yield return null;
        while (DialogueDirector.PlayerBusy || SavePanel.IsOpen || SaveLoader.Loading || TransitionDoor.Busy)
            yield return null;
        bossDefeatPlayed = true;
        bossDefeatQueued = false;
        CutsceneDirector.Ensure().Play(CutsceneScripts.BossDefeat());
    }

    private IEnumerator PlayAfter(float delay, Cutscene cutscene)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        while (DialogueDirector.PlayerBusy || SavePanel.IsOpen || SaveLoader.Loading || TransitionDoor.Busy)
            yield return null;
        CutsceneDirector.Ensure().Play(cutscene);
    }
}
