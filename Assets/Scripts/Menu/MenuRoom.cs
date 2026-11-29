using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Dono do esconderijo: escolhe a sessao e carrega a partida.
// Estatueta = single, radio = hospedar na LAN, painel = entrar na sala encontrada.
public class MenuRoom : MonoBehaviour
{
    [SerializeField] private string gameplayScene = "SampleScene";
    [SerializeField] private float fadeOutSeconds = 0.5f;
    [SerializeField] private float fadeInSeconds = 0.6f;

    private bool leaving;

    public void BeginSinglePlayer()
    {
        NetworkSession.PlaySingle();
        Leave();
    }

    public void BeginHost()
    {
        NetworkSession.PlayHost();
        Leave();
    }

    public void BeginClient(string address)
    {
        NetworkSession.PlayClient(address);
        Leave();
    }

    private void Leave()
    {
        if (leaving) return;
        leaving = true;

        // A partida le a intencao em NetworkBootstrap. Roda no fader (persistente):
        // se este objeto for destruido na troca de cena, a entrada nao morre no meio.
        ScreenFader.Instance.StartCoroutine(LoadGameplay());
    }

    private IEnumerator LoadGameplay()
    {
        yield return ScreenFader.Instance.FadeTo(1f, fadeOutSeconds);

        var load = SceneManager.LoadSceneAsync(gameplayScene);
        if (load == null)
        {
            Debug.LogError($"MenuRoom: cena '{gameplayScene}' nao esta no Build Settings.");
            leaving = false;
            yield return ScreenFader.Instance.FadeTo(0f, fadeInSeconds);
            yield break;
        }

        while (!load.isDone) yield return null;

        yield return ScreenFader.Instance.FadeTo(0f, fadeInSeconds);
    }
}
