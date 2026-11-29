using System.Collections.Generic;
using UnityEngine;

// Ponto onde a rede coloca o jogador na cena de partida.
// O prefab nasce na origem da rede; aqui ele recebe a pose combinada do mapa.
public class NetworkSpawnPoint : MonoBehaviour
{
    private static readonly List<NetworkSpawnPoint> points = new List<NetworkSpawnPoint>();

    public static NetworkSpawnPoint First => points.Count > 0 ? points[0] : null;

    public Vector3 Position => transform.position;
    public Quaternion Rotation => transform.rotation;

    // Um assento por jogador, lado a lado: sem isso dois jogadores nascem no mesmo ponto.
    public Vector3 SeatPosition(int seat)
    {
        if (seat <= 0) return Position;
        return Position + Rotation * (Vector3.right * (0.7f * seat));
    }

    // Sem domain reload a lista sobreviveria entre sessoes de Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => points.Clear();

    private void OnEnable()
    {
        if (!points.Contains(this)) points.Add(this);
    }

    private void OnDisable() => points.Remove(this);
}
