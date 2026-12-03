using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using System.Linq;
using System.Collections.Generic;

public static class ItemWorldBuilder
{
    static readonly string[] Names = {"Gun","Stick","Nail","Cheese","Cookie","Explosive","Medicine","Vela"};
    [MenuItem("Tools/ProjetoAction/Build item prefabs and distribution")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/SampleScene.unity")
            scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var items = new Dictionary<string,GameObject>();
        foreach (string name in Names)
        {
            string path = "Assets/Prefabs/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) { items[name] = existing; continue; }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/" + name + ".fbx");
            if (model == null) throw new System.Exception("Missing model " + name);
            var root = new GameObject(name);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            var renderers = visual.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) throw new System.Exception("Missing mesh " + name);
            var bounds = renderers[0].bounds;
            foreach(var r in renderers) bounds.Encapsulate(r.bounds);
            float max = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            visual.transform.localScale *= 0.65f / Mathf.Max(max, 0.001f);
            bounds = renderers[0].bounds;
            foreach(var r in renderers) bounds.Encapsulate(r.bounds);
            visual.transform.localPosition -= bounds.center;
            var box = root.AddComponent<BoxCollider>();
            box.size = Vector3.Max(bounds.size, Vector3.one * 0.05f);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            root.AddComponent<Pickable>();
            if (name == "Gun")
            {
                var gun = root.AddComponent<Gun>();
                var muzzle = new GameObject("Muzzle").transform;
                muzzle.SetParent(root.transform,false);
                muzzle.localPosition = Vector3.forward * (box.size.z * .5f + .1f);
                var so = new SerializedObject(gun);
                so.FindProperty("muzzle").objectReferenceValue = muzzle;
                so.FindProperty("bulletPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bullet.prefab").GetComponent<Bullet>();
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else if (name == "Stick" || name == "Nail") root.AddComponent<SwingWeapon>();
            else if (name == "Explosive" || name == "Vela") root.AddComponent<ThrowableHazard>();
            else root.AddComponent<Consumable>();
            items[name] = PrefabUtility.SaveAsPrefabAsset(root,path);
            Object.DestroyImmediate(root);
        }
        var areas = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .Where(t => t.name == "COZINHA" || t.name == "AREA_NEVE" || t.name == "AREA_FOGAO" || t.name.StartsWith("AREA_VENTILA") || t.name.StartsWith("AREA_CHEF")).ToArray();
        var nodes = Object.FindObjectsByType<PatrolNode>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        var random = new System.Random(23);
        foreach(var area in areas)
        {
            if (area.Find("DistributedItems") != null) continue;
            var localNodes = nodes.Where(n=>n.transform.IsChildOf(area)).ToArray();
            if (localNodes.Length == 0) { Debug.LogWarning("No patrol nodes under " + area.name); continue; }
            var group = new GameObject("DistributedItems").transform;
            group.SetParent(area,false);
            int count = Mathf.Min(24, localNodes.Length);
            for(int i=0;i<count;i++)
            {
                var node = localNodes[i];
                if (!NavMesh.SamplePosition(node.transform.position, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                var name = Names[i % Names.Length];
                var obj = (GameObject)PrefabUtility.InstantiatePrefab(items[name],group);
                obj.name = name + "_" + i.ToString("D2");
                obj.transform.position = hit.position + Vector3.up * .45f;
                if(obj.TryGetComponent<Gun>(out var gun))
                {
                    var so = new SerializedObject(gun);
                    so.FindProperty("currentAmmo").intValue = random.Next(2,11);
                    so.FindProperty("reserveAmmo").intValue = random.Next(4,26);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                if(obj.TryGetComponent<SwingWeapon>(out var weapon))
                {
                    var so = new SerializedObject(weapon);
                    so.FindProperty("maxDurability").intValue = 15;
                    so.FindProperty("initialDurability").intValue = random.Next(5,16);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            Debug.Log(area.name + ": " + group.childCount + " items");
        }
        foreach(var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            Attach<HealthUI>(canvas.transform.Find("HealthUI"));
            Attach<ItemUI>(canvas.transform.Find("ItemUI"));
            Attach<BagUI>(canvas.transform.Find("BagUI"));
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
    static void Attach<T>(Transform target) where T:MonoBehaviour
    {
        if (target == null) return;
        if (target.GetComponent<T>() == null) target.gameObject.AddComponent<T>();
        target.gameObject.SetActive(true);
    }
}

