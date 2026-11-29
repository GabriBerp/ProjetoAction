using UnityEngine;

// Objeto do esconderijo que ainda nao tem funcao de rede (radio e painel da Fase 1).
// Responde no proprio corpo: escreve o recado na plaquinha e acende a luz de estado.
public class MenuOfflineNotice : MonoBehaviour
{
    [SerializeField] private DiegeticLabel display;
    [SerializeField] private Light indicator;
    [SerializeField] private string message = "Sem rede nesta fase";
    [SerializeField] private Color messageColor = new Color(1f, 0.55f, 0.35f);

    private float pulse;

    public void SetDisplay(DiegeticLabel label) => display = label;

    public void SetIndicator(Light light) => indicator = light;

    public void SetMessage(string value) => message = value;

    public void Activate()
    {
        if (display != null)
        {
            display.SetColor(messageColor);
            display.SetText(message);
            display.SetVisible(true);
        }

        pulse = 1.1f;
        if (indicator != null) indicator.enabled = true;
    }

    private void Update()
    {
        if (pulse <= 0f) return;

        pulse -= Time.deltaTime;

        if (indicator != null)
        {
            float t = Mathf.PingPong(Time.time * 7f, 1f);
            indicator.intensity = Mathf.Lerp(0.25f, 1.6f, t);
        }

        // Termina o aviso com a luz acesa e constante: o objeto continua "sem sinal".
        if (pulse <= 0f && indicator != null) indicator.intensity = 0.45f;
    }
}
