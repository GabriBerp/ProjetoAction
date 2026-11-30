using UnityEngine;

// Conta no radio por que o rato voltou ao esconderijo: host caiu ou a sala nao respondeu.
// O motivo vem de NetworkSession, escrito pelo NetworkBootstrap antes de trocar de cena.
public class MenuReturnNotice : MonoBehaviour
{
    [SerializeField] private DiegeticLabel display;
    [SerializeField] private Light indicator;
    [SerializeField] private Color color = new Color(1f, 0.55f, 0.35f);

    public void SetDisplay(DiegeticLabel value) => display = value;

    public void SetIndicator(Light value) => indicator = value;

    private void Start()
    {
        string reason = NetworkSession.ReturnReason;
        if (string.IsNullOrEmpty(reason)) return;

        NetworkSession.ClearReturnReason();

        if (display != null)
        {
            display.SetColor(color);
            display.SetText(reason);
            display.SetVisible(true);
        }

        // Luz de sinal parada: o radio continua sem sala, mas agora com o recado.
        if (indicator != null)
        {
            indicator.enabled = true;
            indicator.intensity = 0.45f;
        }
    }
}
