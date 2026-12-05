using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Recarrega a cena e reaplica o snapshot. Fica em DontDestroyOnLoad para sobreviver ao
// LoadScene (é ele que segura o preto, aplica o save e devolve a luz).
public class SaveLoader : MonoBehaviour
{
    private static SaveLoader instance;
    private bool loading;

    public static bool Loading => instance != null && instance.loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;

    public static void Load(int index, bool fadeOut = true)
    {
        if (Loading) return;

        var slot = SaveSystem.SlotAt(index);
        if (slot == null) return;

        if (instance == null)
        {
            var go = new GameObject("SaveLoader");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SaveLoader>();
        }

        instance.StartCoroutine(instance.Run(slot, fadeOut));
    }

    private IEnumerator Run(SaveSlotData slot, bool fadeOut)
    {
        loading = true;

        // O ScreenFader clarearia sozinho ao carregar a cena; aqui quem manda no preto é este fluxo.
        ScreenFader.HoldAfterLoad = true;

        yield return ScreenFader.Instance.FadeTo(1f, fadeOut ? 0.5f : 0.05f);

        string scene = string.IsNullOrEmpty(slot.scene) ? SceneManager.GetActiveScene().name : slot.scene;
        var operation = SceneManager.LoadSceneAsync(scene);

        if (operation == null)
        {
            Debug.LogError($"SaveLoader: cena '{scene}' não está no Build Settings.");
            loading = false;
            ScreenFader.HoldAfterLoad = false;
            yield return ScreenFader.Instance.FadeTo(0f, 0.4f);
            yield break;
        }

        while (!operation.isDone) yield return null;

        // Um frame depois do load: Awake/Start e o índice da cena já rodaram.
        yield return null;

        try
        {
            SaveSystem.Apply(slot);
            FeedbackBus.Raise(FeedbackCue.LoadSucceeded, Vector3.zero);
        }
        catch (System.Exception e)
        {
            FeedbackBus.Raise(FeedbackCue.SaveFailed, Vector3.zero);
            // Sem isso uma exceção no meio deixaria a tela preta para sempre.
            Debug.LogError($"SaveLoader: falha ao aplicar o save ({e.Message}).");
        }

        // Respiro curto: voltar do save dentro do alcance de um inimigo não pode matar na hora.
        var look = Object.FindAnyObjectByType<PlayerLook>();
        var health = look != null ? look.GetComponent<Health>() : null;
        if (health != null)
        {
            health.Invulnerable = true;
            StartCoroutine(ClearGrace(health));
        }

        yield return ScreenFader.Instance.FadeTo(0f, 0.6f);
        ScreenFader.HoldAfterLoad = false;
        loading = false;
    }

    private IEnumerator ClearGrace(Health health)
    {
        yield return new WaitForSeconds(1.5f);
        if (health != null && !health.IsDead) health.Invulnerable = false;
    }
}
