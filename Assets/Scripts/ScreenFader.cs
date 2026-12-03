using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Cria o próprio Canvas preto sob demanda: nada pra montar na cena.
// Também devolve a luz sozinho quando uma cena termina de carregar: quem escurece antes
// de um LoadScene (menu, SaveLoader, transições) não precisa lembrar de clarear depois.
public class ScreenFader : MonoBehaviour
{
    private static ScreenFader instance;
    private CanvasGroup group;

    // Quem já controla o preto depois do load (SaveLoader) segura o clareamento automático.
    public static bool HoldAfterLoad { get; set; }

    public static ScreenFader Instance
    {
        get
        {
            if (instance == null) Create();
            return instance;
        }
    }

    public float Alpha => group != null ? group.alpha : 0f;

    // Com "Enter Play Mode Options" (sem domain reload) o static sobreviveria apontando pra um objeto morto.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        HoldAfterLoad = false;
    }

    private static void Create()
    {
        var go = new GameObject("ScreenFader");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ScreenFader>();
        instance.Build();
    }

    private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;

    private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

    // Sem isso a cena carregada pelo menu (que escureceu antes do LoadScene) ficava preta pra sempre.
    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (HoldAfterLoad) return;
        if (group == null || group.alpha <= 0.001f) return;

        StopAllCoroutines();
        StartCoroutine(FadeInAfterLoad());
    }

    private IEnumerator FadeInAfterLoad()
    {
        // Um frame de respiro: o Start da cena nova roda com a tela ainda coberta.
        yield return null;
        yield return FadeTo(0f, 0.6f);
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        var imageGo = new GameObject("Black", typeof(RectTransform), typeof(Image));
        imageGo.transform.SetParent(transform, false);

        var rect = (RectTransform)imageGo.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = imageGo.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;
    }

    public IEnumerator FadeTo(float target, float duration)
    {
        float start = group.alpha;

        if (duration <= 0f)
        {
            group.alpha = target;
            yield break;
        }

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(start, target, t / duration);
            yield return null;
        }
        group.alpha = target;
    }
}
