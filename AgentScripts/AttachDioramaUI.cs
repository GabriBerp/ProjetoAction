using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

var sb = new StringBuilder();
var canvas = GameObject.Find("Canvas");
if (canvas == null) { sb.AppendLine("sem Canvas"); return sb.ToString(); }

void Attach(string childName, System.Type type)
{
    var child = canvas.transform.Find(childName);
    if (child == null) { sb.AppendLine("FALTANDO " + childName); return; }

    if (child.GetComponent(type) == null) child.gameObject.AddComponent(type);
    child.gameObject.SetActive(true);
    sb.AppendLine(childName + " ativo=" + child.gameObject.activeSelf + " componente=" + (child.GetComponent(type) != null));
}

Attach("HealthUI", typeof(HealthUI));
Attach("ItemUI", typeof(ItemUI));
Attach("BagUI", typeof(BagUI));

EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
EditorSceneManager.SaveOpenScenes();
AssetDatabase.SaveAssets();
sb.AppendLine("salvo");
sb.ToString()
