using UnityEngine;

// Medidas do esconderijo num só lugar: construtor da cena e câmera usam os mesmos pontos.
public static class HideoutLayout
{
    public const string GameScene = "SampleScene";
    public const float RatHeight = 0.34f;
    public const float SkinRatHeight = 0.30f;

    public static readonly Vector3 MainCameraPosition = new Vector3(0.55f, 0.72f, -0.72f);
    public static readonly Vector3 MainCameraTarget = new Vector3(0.0f, 0.30f, 0.35f);
    public static readonly Vector3 SkinCameraPosition = new Vector3(0.45f, 0.85f, -0.42f);
    public static readonly Vector3 SkinCameraTarget = new Vector3(-0.79f, 0.48f, 0.50f);

    // O rato do meio, em cima de um caixote.
    public static readonly Vector3 PlayPosition = new Vector3(0.0f, 0.16f, 0.22f);
    public static readonly Vector3 PlayCrateCenter = new Vector3(0.0f, 0.08f, 0.22f);
    public static readonly Vector3 PlayCrateSize = new Vector3(0.34f, 0.16f, 0.30f);

    // O X de tábuas pendurado no canto alto, perto da parede do fundo.
    public static readonly Vector3 ExitPosition = new Vector3(0.62f, 0.6f, 0.84f);

    // A toca que leva para a cozinha (iniciar a partida).
    public static readonly Vector3 EnterPosition = new Vector3(-0.35f, 0.17f, 0.88f);

    // A plaquinha "VOLTAR", na parede esquerda acima da prateleira.
    public static readonly Vector3 BackPosition = new Vector3(-0.875f, 0.72f, -0.05f);

    // Prateleira das skins, na parede esquerda.
    public static readonly Vector3 SkinShelfCenter = new Vector3(-0.79f, 0.42f, 0.47f);
    public static readonly Vector3 SkinShelfSize = new Vector3(0.2f, 0.03f, 0.95f);
    public static readonly float[] SkinZ = { 0.10f, 0.35f, 0.60f, 0.85f };
    public static readonly Vector3 SkinViewer = new Vector3(0.45f, 0.85f, -0.42f);

    public static Vector3 EulerFromTo(Vector3 from, Vector3 to)
    {
        Vector3 direction = (to - from).normalized;
        return Quaternion.LookRotation(direction, Vector3.up).eulerAngles;
    }

    // O rato do modelo olha para +Z.
    public static Quaternion FaceTowards(Vector3 from, Vector3 viewer)
    {
        Vector3 direction = viewer - from;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector3.back;
        return Quaternion.LookRotation(direction.normalized, Vector3.up);
    }
}
