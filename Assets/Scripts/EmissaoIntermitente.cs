using System.Collections;
using UnityEngine;

public class EmissaoIntermitente : MonoBehaviour
{
    [SerializeField] private ParticleSystem particulas;
    [SerializeField] private float tempoEmitindo = 3f;  // X
    [SerializeField] private float tempoParado = 2f;    // Y

    private Coroutine ciclo;
    private bool desligado;

    private void Start()
    {
        if (particulas == null) particulas = GetComponent<ParticleSystem>();
        if (!desligado) ciclo = StartCoroutine(Ciclo());
    }

    private IEnumerator Ciclo()
    {
        while (true)
        {
            particulas.Play();
            yield return new WaitForSeconds(tempoEmitindo);

            // StopEmitting para de criar novas partículas,
            // mas deixa as existentes terminarem a vida naturalmente
            particulas.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            yield return new WaitForSeconds(tempoParado);
        }
    }

    // Desliga de vez: encerra o ciclo, apaga as particulas existentes e desabilita
    // a emissao, para que nenhum Play() posterior volte a spawnar lava.
    public void PararDefinitivamente()
    {
        desligado = true;

        if (ciclo != null)
        {
            StopCoroutine(ciclo);
            ciclo = null;
        }

        if (particulas == null) particulas = GetComponent<ParticleSystem>();
        if (particulas == null) return;

        var emission = particulas.emission;
        emission.enabled = false;

        particulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
