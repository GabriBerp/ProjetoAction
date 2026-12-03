using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

var sb = new StringBuilder();
var bag = GameObject.Find("Canvas").transform.Find("BagUI").GetComponent<BagUI>();
var so = new SerializedObject(bag);
so.FindProperty("depthStep").floatValue = 10f;
so.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(bag);
EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
EditorSceneManager.SaveOpenScenes();
sb.AppendLine("depth=" + so.FindProperty("depthStep").floatValue);
sb.ToString()
