using System.Collections.Generic;
using UnityEngine;

// Os objetos clicáveis do esconderijo: o rato (jogar), o X de tábuas (sair),
// os quatro ratos de skin e as plaquinhas de entrar/voltar.
public static class HideoutButtons
{
    public class Result
    {
        public Material[] Materials;
        public Transform[] Anchors;
    }

    private const string Wood = "Assets/Materials/Wood.mat";
    private const string WoodOld = "Assets/Materials/WoodOld.mat";
    private const string Iron = "Assets/Materials/Iron.mat";
    private const string Rope = "Assets/Materials/Rope.mat";
    private const string Cardboard = "Assets/Materials/Cardboard.mat";
    private const string Paper = "Assets/Materials/WhiteConcrete.mat";
    private const string Black = "Assets/Materials/BlackConcrete.mat";

    private const string WhiteSkin = "Assets/Materials/RatsSkins/WhiteRat_Material.mat";
    private const string LightGraySkin = "Assets/Materials/RatsSkins/LightGrayRat_Material.mat";
    private const string DarkGraySkin = "Assets/Materials/RatsSkins/DarkGrayRat_Material.mat";
    private const string BlackSkin = "Assets/Materials/RatsSkins/BlackRat_Material.mat";

    private static readonly Color LabelColor = new Color(0.96f, 0.92f, 0.82f);

    public static Result Build(Transform root, HideoutMenu menu)
    {
        var materials = new[]
        {
            HideoutGeometry.Mat(WhiteSkin),
            HideoutGeometry.Mat(LightGraySkin),
            HideoutGeometry.Mat(DarkGraySkin),
            HideoutGeometry.Mat(BlackSkin)
        };

        var labels = new[] { "BRANCO", "CINZA\nCLARO", "CINZA\nESCURO", "PRETO" };

        PlayRat(root, menu);
        var anchors = SkinCorner(root, menu, materials, labels);

        ExitPlanks(root, menu);
        EnterHole(root, menu);
        BackTag(root, menu);

        return new Result { Materials = materials, Anchors = anchors };
    }

    private static void PlayRat(Transform root, HideoutMenu menu)
    {
        Vector3 spot = HideoutLayout.PlayPosition;
        RatButton(root, menu, "BotaoJogar", spot, HideoutLayout.FaceTowards(spot, new Vector3(0.42f, 0f, -0.9f)),
            HideoutGeometry.Mat(WhiteSkin), HideoutLayout.RatHeight, MenuCommand.Play, -1);
    }

    private static Transform[] SkinCorner(Transform root, HideoutMenu menu, Material[] materials, string[] labels)
    {
        HideoutGeometry.Box("PrateleiraSkins", root, HideoutLayout.SkinShelfCenter, HideoutLayout.SkinShelfSize,
            HideoutGeometry.Mat(Wood));

        HideoutGeometry.Box("SuporteSkinA", root, new Vector3(-0.82f, 0.385f, 0.1f), new Vector3(0.12f, 0.07f, 0.03f),
            HideoutGeometry.Mat(Iron));
        HideoutGeometry.Box("SuporteSkinB", root, new Vector3(-0.82f, 0.385f, 0.84f), new Vector3(0.12f, 0.07f, 0.03f),
            HideoutGeometry.Mat(Iron));

        var anchors = new Transform[materials.Length];

        for (int i = 0; i < materials.Length; i++)
        {
            float z = HideoutLayout.SkinZ[i];
            var spot = new Vector3(-0.79f, 0.435f, z);

            var button = RatButton(root, menu, "Skin" + labels[i].Replace("\n", ""), spot,
                HideoutLayout.FaceTowards(spot, new Vector3(0.6f, 0f, z)), materials[i],
                HideoutLayout.SkinRatHeight, MenuCommand.Skin, i);

            anchors[i] = button.transform;

            var plaqueSpot = new Vector3(-0.884f, 0.3f, z);
            HideoutGeometry.Sign("Placa" + i, root, labels[i], plaqueSpot, HideoutLayout.SkinViewer,
                new Vector2(0.15f, 0.085f), 0.046f, HideoutGeometry.Mat(WoodOld), LabelColor);
        }

        return anchors;
    }

    private static MenuButton RatButton(Transform parent, HideoutMenu menu, string name, Vector3 position,
        Quaternion rotation, Material skin, float height, MenuCommand command, int skinIndex)
    {
        var root = HideoutGeometry.Node(name, parent, position, rotation);

        HideoutGeometry.Rat("Rato", root.transform, Vector3.zero, Quaternion.identity, skin, height);

        // Cópia branca, escondida até o mouse passar por cima.
        var outlineRoot = HideoutGeometry.Node("Contorno", root.transform, Vector3.zero);
        HideoutGeometry.Rat("RatoContorno", outlineRoot.transform, Vector3.zero, Quaternion.identity, skin, height);
        var outline = outlineRoot.AddComponent<MenuOutline>();
        outlineRoot.SetActive(false);

        var collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, height * 0.5f, 0.02f);
        collider.size = new Vector3(height * 0.8f, height, height * 1.15f);

        var button = root.AddComponent<MenuButton>();
        button.Init(menu, command, skinIndex, outline);
        return button;
    }

    private static void ExitPlanks(Transform root, HideoutMenu menu)
    {
        var exit = HideoutGeometry.Node("BotaoSair", root, HideoutLayout.ExitPosition);

        HideoutGeometry.Box("TabuaA", exit.transform, Vector3.zero, new Vector3(0.4f, 0.075f, 0.03f),
            HideoutGeometry.Mat(WoodOld), Quaternion.Euler(0f, 0f, 45f));
        HideoutGeometry.Box("TabuaB", exit.transform, Vector3.zero, new Vector3(0.4f, 0.075f, 0.03f),
            HideoutGeometry.Mat(Wood), Quaternion.Euler(0f, 0f, -45f));

        // Corda e prego: o X está pendurado no canto, não apoiado.
        HideoutGeometry.Cylinder("Corda", exit.transform, new Vector3(0f, 0.3f, 0f), 0.008f, 0.34f,
            HideoutGeometry.Mat(Rope));
        HideoutGeometry.Sphere("Prego", exit.transform, new Vector3(0f, 0.47f, 0f), 0.02f, HideoutGeometry.Mat(Iron));

        var outlineRoot = HideoutGeometry.Node("Contorno", exit.transform, Vector3.zero);
        HideoutGeometry.Box("TabuaContornoA", outlineRoot.transform, Vector3.zero, new Vector3(0.4f, 0.075f, 0.03f),
            HideoutGeometry.Mat(WoodOld), Quaternion.Euler(0f, 0f, 45f));
        HideoutGeometry.Box("TabuaContornoB", outlineRoot.transform, Vector3.zero, new Vector3(0.4f, 0.075f, 0.03f),
            HideoutGeometry.Mat(Wood), Quaternion.Euler(0f, 0f, -45f));
        var outline = outlineRoot.AddComponent<MenuOutline>();
        outlineRoot.SetActive(false);

        var collider = exit.AddComponent<BoxCollider>();
        collider.size = new Vector3(0.46f, 0.46f, 0.1f);

        var button = exit.AddComponent<MenuButton>();
        button.Init(menu, MenuCommand.Exit, -1, outline);
    }

    private static void EnterHole(Transform root, HideoutMenu menu)
    {
        var hole = HideoutGeometry.Node("BotaoEntrar", root, HideoutLayout.EnterPosition);

        HideoutGeometry.Cylinder("Toca", hole.transform, new Vector3(0f, 0f, 0.012f), 0.26f, 0.03f,
            HideoutGeometry.Mat(Black), Quaternion.Euler(90f, 0f, 0f));

        var plaqueSpot = HideoutLayout.EnterPosition + new Vector3(0f, 0.17f, -0.01f);
        var plaque = HideoutGeometry.Sign("Entrar", root, "ENTRAR", plaqueSpot, HideoutLayout.MainCameraPosition,
            new Vector2(0.24f, 0.07f), 0.04f, HideoutGeometry.Mat(Cardboard), LabelColor);

        var holeOutlineRoot = HideoutGeometry.Node("Contorno", hole.transform, new Vector3(0f, 0f, 0.012f));
        HideoutGeometry.Cylinder("TocaContorno", holeOutlineRoot.transform, Vector3.zero, 0.26f, 0.03f,
            HideoutGeometry.Mat(Black), Quaternion.Euler(90f, 0f, 0f));
        var holeOutline = holeOutlineRoot.AddComponent<MenuOutline>();
        holeOutlineRoot.SetActive(false);

        var plaqueOutline = HideoutGeometry.PlaqueOutline("ContornoPlaca", root, plaque,
            HideoutGeometry.Mat(Cardboard));

        var collider = hole.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 0.06f, -0.01f);
        collider.size = new Vector3(0.3f, 0.4f, 0.09f);

        var button = hole.AddComponent<MenuButton>();
        button.Init(menu, MenuCommand.EnterGame, -1, holeOutline, plaqueOutline);
    }

    private static void BackTag(Transform root, HideoutMenu menu)
    {
        var back = HideoutGeometry.Node("BotaoVoltar", root, HideoutLayout.BackPosition);

        var plaque = HideoutGeometry.Sign("Voltar", root, "VOLTAR", HideoutLayout.BackPosition,
            HideoutLayout.SkinViewer, new Vector2(0.3f, 0.075f), 0.04f, HideoutGeometry.Mat(WoodOld), LabelColor);
        var plaqueOutline = HideoutGeometry.PlaqueOutline("ContornoPlaca", root, plaque,
            HideoutGeometry.Mat(WoodOld));

        var collider = back.AddComponent<BoxCollider>();
        collider.size = new Vector3(0.09f, 0.17f, 0.38f);

        var button = back.AddComponent<MenuButton>();
        button.Init(menu, MenuCommand.Back, -1, plaqueOutline);
    }
}
