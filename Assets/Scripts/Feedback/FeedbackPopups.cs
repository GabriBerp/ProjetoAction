using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Textos flutuantes no mundo (numeros de dano etc.), em pool, criados por codigo:
// nao precisa de prefab. Usa TextMeshPro 3D, sem Canvas.
public class FeedbackPopups : MonoBehaviour
{
    [SerializeField] private int maxActive = 24;
    [SerializeField] private float lifetime = 0.9f;
    [SerializeField] private float riseSpeed = 0.8f;
    [SerializeField] private float fontSize = 3f;
    [SerializeField] private float horizontalJitter = 0.15f;
    [SerializeField] private float referenceDistance = 3f;
    [SerializeField] private Vector2 scaleRange = new Vector2(0.7f, 3f);
    [Tooltip("Vazio = fonte padrao do TMP.")]
    [SerializeField] private TMP_FontAsset font;

    private class Popup
    {
        public TextMeshPro Text;
        public Vector3 Origin;
        public float Age;
        public Color Color;
    }

    private readonly List<Popup> active = new List<Popup>();
    private readonly Stack<Popup> free = new Stack<Popup>();
    private readonly Dictionary<FeedbackCue, AudioClip> cueClips = new();
    private AudioSource cueSource;

    public static void Sound(string clipName, Vector3 position)
    {
        var clip = Resources.Load<AudioClip>("GameplaySounds/" + clipName);
        if (clip != null) AudioSource.PlayClipAtPoint(clip, position, 0.8f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneFeedback()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= InstallSceneFeedback;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += InstallSceneFeedback;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InstallInitialSceneFeedback() =>
        InstallSceneFeedback(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),
            UnityEngine.SceneManagement.LoadSceneMode.Single);

    private static void InstallSceneFeedback(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (FindAnyObjectByType<FeedbackPopups>() != null)
            return;
        new GameObject("Feedback de jogo").AddComponent<FeedbackPopups>();
    }

    private void Awake()
    {
        cueSource = gameObject.AddComponent<AudioSource>();
        cueSource.playOnAwake = false;
        cueSource.volume = 0.22f;
        AddCue(FeedbackCue.Pickup, 520f, 710f);
        AddCue(FeedbackCue.Store, 420f, 280f);
        AddCue(FeedbackCue.Retrieve, 360f, 520f);
        AddCue(FeedbackCue.WeaponBroken, 230f, 90f);
        AddCue(FeedbackCue.PerfectParry, 700f, 980f);
        AddCue(FeedbackCue.PuzzleCompleted, 440f, 660f);
        AddCue(FeedbackCue.CubeDocked, 370f, 480f);
        AddCue(FeedbackCue.BossTail, 180f, 360f);
        AddCue(FeedbackCue.BossJump, 280f, 120f);
        AddCue(FeedbackCue.BossMissile, 350f, 750f);
        AddCue(FeedbackCue.BossPhaseTwo, 150f, 460f);
        AddCue(FeedbackCue.ButtonPressed, 650f, 330f, .11f);
        AddCue(FeedbackCue.MenuClick, 830f, 510f, .09f);
        AddCue(FeedbackCue.PanelOpen, 420f, 630f);
        AddCue(FeedbackCue.PanelClose, 630f, 420f);
        AddCue(FeedbackCue.SaveSucceeded, 523f, 784f, .37f);
        AddCue(FeedbackCue.SaveFailed, 320f, 155f, .26f);
        AddCue(FeedbackCue.LoadSucceeded, 392f, 660f, .30f);
        AddCue(FeedbackCue.DialogueAdvance, 510f, 690f, .07f);
        AddCue(FeedbackCue.Empty, 220f, 155f, .07f);
        AddCue(FeedbackCue.BagFull, 240f, 170f);
        AddCue(FeedbackCue.BagEmpty, 380f, 185f);
        AddCue(FeedbackCue.UseFailed, 375f, 175f);
        AddCue(FeedbackCue.Reload, 200f, 415f, .15f);
        AddCue(FeedbackCue.ReloadComplete, 415f, 610f, .17f);
        AddCue(FeedbackCue.Blocked, 260f, 135f, .09f);
        AddCue(FeedbackCue.GuardBroken, 330f, 125f, .18f);
        AddCue(FeedbackCue.ToggleOn, 280f, 560f);
        AddCue(FeedbackCue.ToggleOff, 560f, 280f);
    }

    private void AddCue(FeedbackCue cue, float startHz, float endHz, float duration = .125f)
    {
        const int sampleRate = 22050;
        var samples = new float[Mathf.RoundToInt(sampleRate * duration)];
        float phase = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float progress = (float)i / samples.Length;
            phase += 2f * Mathf.PI * Mathf.Lerp(startHz, endHz, progress) / sampleRate;
            samples[i] = Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * progress);
        }
        var clip = AudioClip.Create(cue.ToString(), samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        cueClips.Add(cue, clip);
    }

    private void OnDestroy()
    {
        foreach (var clip in cueClips.Values) Destroy(clip);
    }

    private void OnEnable() => FeedbackBus.Raised += OnCue;
    private void OnDisable() => FeedbackBus.Raised -= OnCue;

    private void OnCue(FeedbackCue cue, Vector3 position, int value)
    {
        if (cueClips.TryGetValue(cue, out var clip)) cueSource.PlayOneShot(clip);
        if (!FeedbackBus.TryDescribe(cue, value, out string text, out Color color)) return;

        var cam = Camera.main;
        Vector3 jitter = cam != null ? cam.transform.right * Random.Range(-horizontalJitter, horizontalJitter) : Vector3.zero;

        Popup popup = Acquire();
        popup.Origin = position + jitter;
        popup.Age = 0f;
        popup.Color = color;
        popup.Text.text = text;
        popup.Text.fontSize = fontSize * AccessibilityOptions.TextScale;
        popup.Text.color = color;
        popup.Text.gameObject.SetActive(true);
        active.Add(popup);
    }

    private Popup Acquire()
    {
        if (free.Count > 0) return free.Pop();

        if (active.Count >= maxActive)
        {
            Popup oldest = active[0];
            active.RemoveAt(0);
            return oldest;
        }

        var go = new GameObject("Popup");
        go.transform.SetParent(transform, false);
        var text = go.AddComponent<TextMeshPro>();
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        if (font != null) text.font = font;
        return new Popup { Text = text };
    }

    private void Update()
    {
        var cam = Camera.main;
        if (cam == null) return;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Popup popup = active[i];
            popup.Age += Time.deltaTime;
            float t = popup.Age / lifetime;

            if (t >= 1f)
            {
                popup.Text.gameObject.SetActive(false);
                active.RemoveAt(i);
                free.Push(popup);
                continue;
            }

            Vector3 position = popup.Origin + Vector3.up * (riseSpeed * popup.Age);
            Transform tf = popup.Text.transform;
            tf.position = position;
            tf.rotation = cam.transform.rotation;

            float distance = Vector3.Distance(position, cam.transform.position);
            tf.localScale = Vector3.one * Mathf.Clamp(distance / referenceDistance, scaleRange.x, scaleRange.y);

            Color color = popup.Color;
            color.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            popup.Text.color = color;
        }
    }
}
