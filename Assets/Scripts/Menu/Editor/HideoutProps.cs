using UnityEngine;
using UnityEngine.Rendering;

// Tudo o que é cenário no esconderijo: a toca de madeira, a caminha, os armários,
// a prateleira de tralhas e a luz. Nada aqui tem collider — só os botões são miráveis.
public static class HideoutProps
{
    private const string Wood = "Assets/Materials/Wood.mat";
    private const string WoodOld = "Assets/Materials/WoodOld.mat";
    private const string Cardboard = "Assets/Materials/Cardboard.mat";
    private const string Fabric = "Assets/Materials/Fabric.mat";
    private const string Rust = "Assets/Materials/Rust.mat";
    private const string Iron = "Assets/Materials/Iron.mat";
    private const string Rope = "Assets/Materials/Rope.mat";
    private const string Dark = "Assets/Materials/InteriorDark.mat";
    private const string Paper = "Assets/Materials/WhiteConcrete.mat";

    public static void Build(Transform root)
    {
        BuildShell(root);
        BuildPlayCrate(root);
        BuildBed(root);
        BuildCabinet(root);
        BuildLittleCabinet(root);
        BuildWallShelf(root);
        BuildScraps(root);
        BuildLamp(root);
        BuildLighting(root);
    }

    private static Material M(string path) => HideoutGeometry.Mat(path);

    private static void BuildShell(Transform root)
    {
        HideoutGeometry.Box("Chao", root, new Vector3(0f, -0.05f, 0f), new Vector3(1.8f, 0.1f, 1.8f), M(WoodOld));
        HideoutGeometry.Box("ParedeFundo", root, new Vector3(0f, 0.55f, 0.92f), new Vector3(1.8f, 1.1f, 0.06f), M(WoodOld));
        HideoutGeometry.Box("ParedeEsquerda", root, new Vector3(-0.92f, 0.55f, 0f), new Vector3(0.06f, 1.1f, 1.8f), M(WoodOld));
        HideoutGeometry.Box("ParedeDireita", root, new Vector3(0.92f, 0.55f, 0f), new Vector3(0.06f, 1.1f, 1.8f), M(WoodOld));
        HideoutGeometry.Box("ParedeFrente", root, new Vector3(0f, 0.55f, -0.92f), new Vector3(1.8f, 1.1f, 0.06f), M(WoodOld));
        HideoutGeometry.Box("Teto", root, new Vector3(0f, 1.1f, 0f), new Vector3(1.8f, 0.05f, 1.8f), M(Dark));

        // Vigas e assoalho: dá escala de toca pequena, não de sala.
        HideoutGeometry.Box("VigaFundo", root, new Vector3(0f, 1.02f, 0.6f), new Vector3(1.8f, 0.06f, 0.08f), M(Wood));
        HideoutGeometry.Box("VigaFrente", root, new Vector3(0f, 1.02f, -0.35f), new Vector3(1.8f, 0.06f, 0.08f), M(Wood));

        for (int i = 0; i < 4; i++)
        {
            float z = -0.66f + i * 0.44f;
            HideoutGeometry.Box("TabuaChao" + i, root, new Vector3(0f, 0.008f, z), new Vector3(1.78f, 0.012f, 0.2f), M(Wood));
        }

        // Papelão pregado nas paredes: remendo de toca, não acabamento.
        HideoutGeometry.Box("RemendoEsquerda", root, new Vector3(-0.885f, 0.5f, -0.55f), new Vector3(0.012f, 0.55f, 0.42f), M(Cardboard));
        HideoutGeometry.Box("RemendoFundo", root, new Vector3(0.72f, 0.34f, 0.885f), new Vector3(0.34f, 0.3f, 0.012f), M(Cardboard));
        HideoutGeometry.Box("RemendoFundo2", root, new Vector3(-0.3f, 0.8f, 0.885f), new Vector3(0.42f, 0.18f, 0.012f), M(Cardboard));
    }

    private static void BuildPlayCrate(Transform root)
    {
        var crate = HideoutGeometry.Box("Caixote", root, HideoutLayout.PlayCrateCenter, HideoutLayout.PlayCrateSize, M(WoodOld));

        HideoutGeometry.Box("CaixoteTampa", crate.transform, new Vector3(0f, 0.5f, 0f), new Vector3(1.04f, 0.1f, 1.04f), M(Wood));
        HideoutGeometry.Box("CaixoteFita", crate.transform, new Vector3(0f, 0.5f, 0f), new Vector3(1.06f, 0.09f, 0.16f), M(Cardboard));
    }

    private static void BuildBed(Transform root)
    {
        var bed = HideoutGeometry.Node("Caminha", root, new Vector3(-0.6f, 0f, 0.62f), Quaternion.Euler(0f, 10f, 0f));

        HideoutGeometry.Box("Estrutura", bed.transform, new Vector3(0f, 0.055f, 0f), new Vector3(0.42f, 0.03f, 0.3f), M(Wood));
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? -0.18f : 0.18f;
            float z = i < 2 ? -0.12f : 0.12f;
            HideoutGeometry.Box("Pe" + i, bed.transform, new Vector3(x, 0.025f, z), new Vector3(0.024f, 0.05f, 0.024f), M(WoodOld));
        }

        HideoutGeometry.Box("Colchao", bed.transform, new Vector3(0f, 0.09f, 0f), new Vector3(0.38f, 0.04f, 0.26f), M(Fabric));
        HideoutGeometry.Box("Cobertor", bed.transform, new Vector3(0.06f, 0.112f, 0f), new Vector3(0.24f, 0.018f, 0.26f), M(Fabric),
            Quaternion.Euler(0f, 4f, 0f));
        HideoutGeometry.Box("Travesseiro", bed.transform, new Vector3(-0.16f, 0.112f, 0f), new Vector3(0.08f, 0.035f, 0.18f), M(Paper));
    }

    private static void BuildCabinet(Transform root)
    {
        var cabinet = HideoutGeometry.Node("Armario", root, new Vector3(0.6f, 0f, 0.79f));

        HideoutGeometry.Box("Corpo", cabinet.transform, new Vector3(0f, 0.17f, 0f), new Vector3(0.3f, 0.34f, 0.16f), M(WoodOld));
        HideoutGeometry.Box("Tampo", cabinet.transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.33f, 0.02f, 0.18f), M(Wood));

        HideoutGeometry.Box("PortaEsquerda", cabinet.transform, new Vector3(-0.072f, 0.17f, -0.088f), new Vector3(0.13f, 0.26f, 0.012f), M(Cardboard));
        HideoutGeometry.Box("PortaDireita", cabinet.transform, new Vector3(0.072f, 0.17f, -0.088f), new Vector3(0.13f, 0.26f, 0.012f), M(Cardboard));
        HideoutGeometry.Sphere("PuxadorEsquerdo", cabinet.transform, new Vector3(-0.025f, 0.17f, -0.1f), 0.018f, M(Iron));
        HideoutGeometry.Sphere("PuxadorDireito", cabinet.transform, new Vector3(0.025f, 0.17f, -0.1f), 0.018f, M(Iron));

        HideoutGeometry.Box("PeEsquerdo", cabinet.transform, new Vector3(-0.12f, 0.012f, -0.06f), new Vector3(0.025f, 0.024f, 0.025f), M(WoodOld));
        HideoutGeometry.Box("PeDireito", cabinet.transform, new Vector3(0.12f, 0.012f, -0.06f), new Vector3(0.025f, 0.024f, 0.025f), M(WoodOld));
    }

    private static void BuildLittleCabinet(Transform root)
    {
        var cabinet = HideoutGeometry.Node("Armarinho", root, new Vector3(-0.83f, 0f, -0.45f));

        HideoutGeometry.Box("Corpo", cabinet.transform, new Vector3(0f, 0.13f, 0f), new Vector3(0.12f, 0.26f, 0.2f), M(WoodOld));
        HideoutGeometry.Box("Tampo", cabinet.transform, new Vector3(0f, 0.27f, 0f), new Vector3(0.14f, 0.02f, 0.22f), M(Wood));
        HideoutGeometry.Box("Porta", cabinet.transform, new Vector3(0.062f, 0.13f, 0f), new Vector3(0.012f, 0.2f, 0.16f), M(Cardboard));
        HideoutGeometry.Sphere("Puxador", cabinet.transform, new Vector3(0.072f, 0.13f, 0.05f), 0.016f, M(Iron));

        // Vela acesa em cima do armarinho: a luz do canto esquerdo.
        HideoutGeometry.Cylinder("Vela", cabinet.transform, new Vector3(-0.02f, 0.31f, 0.04f), 0.03f, 0.07f, M(Paper));
        HideoutGeometry.Sphere("Chama", cabinet.transform, new Vector3(-0.02f, 0.355f, 0.04f), 0.018f, M(Rust));
    }

    private static void BuildWallShelf(Transform root)
    {
        HideoutGeometry.Box("Prateleira", root, new Vector3(-0.15f, 0.52f, 0.82f), new Vector3(0.8f, 0.025f, 0.14f), M(Wood));
        HideoutGeometry.Box("SuporteA", root, new Vector3(-0.5f, 0.47f, 0.84f), new Vector3(0.025f, 0.09f, 0.1f), M(Iron));
        HideoutGeometry.Box("SuporteB", root, new Vector3(0.2f, 0.47f, 0.84f), new Vector3(0.025f, 0.09f, 0.1f), M(Iron));

        // Tralhas em cima da prateleira.
        HideoutGeometry.Cylinder("Tampa", root, new Vector3(-0.44f, 0.539f, 0.82f), 0.05f, 0.012f, M(Rust));
        HideoutGeometry.Cylinder("Carretel", root, new Vector3(-0.18f, 0.568f, 0.82f), 0.06f, 0.07f, M(Wood));
        HideoutGeometry.Cylinder("CarretelMiolo", root, new Vector3(-0.18f, 0.568f, 0.82f), 0.032f, 0.074f, M(Rope));
        HideoutGeometry.Cylinder("Botao", root, new Vector3(-0.03f, 0.535f, 0.8f), 0.028f, 0.005f, M(Paper));
        HideoutGeometry.Box("CaixaFosforo", root, new Vector3(0.14f, 0.545f, 0.82f), new Vector3(0.075f, 0.022f, 0.045f), M(Cardboard),
            Quaternion.Euler(0f, 12f, 0f));
        HideoutGeometry.Cylinder("Vidro", root, new Vector3(0.34f, 0.568f, 0.82f), 0.048f, 0.07f, M(Iron));
        HideoutGeometry.Cylinder("Moeda", root, new Vector3(0.06f, 0.534f, 0.78f), 0.034f, 0.005f, M(Rust));
    }

    private static void BuildScraps(Transform root)
    {
        var rng = new System.Random(11);

        // Bolinhas de papel e farelos espalhados pelo chão.
        for (int i = 0; i < 6; i++)
        {
            var spot = new Vector3(-0.55f + (float)rng.NextDouble() * 1.1f, 0.022f,
                -0.55f + (float)rng.NextDouble() * 1.2f);
            HideoutGeometry.Sphere("Papel" + i, root, spot, 0.035f + (float)rng.NextDouble() * 0.025f, M(Paper));
        }

        for (int i = 0; i < 3; i++)
        {
            var spot = new Vector3(-0.6f + (float)rng.NextDouble() * 1.15f, 0.006f,
                -0.6f + (float)rng.NextDouble() * 1.2f);
            HideoutGeometry.Box("Folha" + i, root, spot, new Vector3(0.1f, 0.004f, 0.13f), M(Paper),
                Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
        }

        // Tampinhas, pregos, botões e barbante: sucata miúda no chão.
        HideoutGeometry.Cylinder("Tampinha", root, new Vector3(-0.32f, 0.012f, -0.18f), 0.05f, 0.012f, M(Rust));
        HideoutGeometry.Cylinder("Tampinha2", root, new Vector3(0.46f, 0.012f, 0.48f), 0.048f, 0.012f, M(Rust));
        HideoutGeometry.Cylinder("Prego", root, new Vector3(0.24f, 0.008f, -0.32f), 0.007f, 0.07f, M(Iron),
            Quaternion.Euler(90f, 20f, 0f));
        HideoutGeometry.Cylinder("Prego2", root, new Vector3(-0.48f, 0.008f, 0.14f), 0.006f, 0.055f, M(Iron),
            Quaternion.Euler(90f, -35f, 0f));
        HideoutGeometry.Cylinder("Botao2", root, new Vector3(-0.12f, 0.01f, -0.42f), 0.03f, 0.005f, M(Iron));
        HideoutGeometry.Cylinder("Barbante", root, new Vector3(0.12f, 0.008f, 0.05f), 0.006f, 0.16f, M(Rope),
            Quaternion.Euler(90f, 60f, 0f));
        HideoutGeometry.Box("Palito", root, new Vector3(-0.2f, 0.007f, 0.36f), new Vector3(0.005f, 0.005f, 0.06f), M(Wood),
            Quaternion.Euler(0f, 40f, 0f));
        HideoutGeometry.Cylinder("Biscoito", root, new Vector3(0.42f, 0.014f, 0.02f), 0.07f, 0.014f, M(Wood));
    }

    private static void BuildLamp(Transform root)
    {
        HideoutGeometry.Cylinder("Cordao", root, new Vector3(0.12f, 0.99f, 0.18f), 0.006f, 0.16f, M(Rope));
        HideoutGeometry.Sphere("Lampada", root, new Vector3(0.12f, 0.9f, 0.18f), 0.05f, M(Paper));
    }

    private static void BuildLighting(Transform root)
    {
        var lamp = new GameObject("LuzPrincipal", typeof(Light));
        lamp.transform.SetParent(root, false);
        lamp.transform.localPosition = new Vector3(0.12f, 0.86f, 0.18f);

        var point = lamp.GetComponent<Light>();
        point.type = LightType.Point;
        point.color = new Color(1f, 0.84f, 0.62f);
        point.range = 2.6f;
        point.intensity = 2.4f;
        point.shadows = LightShadows.Soft;

        var candle = new GameObject("LuzVela", typeof(Light));
        candle.transform.SetParent(root, false);
        candle.transform.localPosition = new Vector3(-0.85f, 0.37f, -0.41f);

        var warm = candle.GetComponent<Light>();
        warm.type = LightType.Point;
        warm.color = new Color(1f, 0.66f, 0.34f);
        warm.range = 1.1f;
        warm.intensity = 0.9f;
        warm.shadows = LightShadows.None;
    }
}
