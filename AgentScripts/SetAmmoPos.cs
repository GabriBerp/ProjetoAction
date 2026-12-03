using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

var sb = new StringBuilder();
var item = GameObject.Find("Canvas").transform.Find("ItemUI").GetComponent<ItemUI>();
var so = new SerializedObject(item);
so.FindProperty("ammoPosition").vector3Value = new Vector3(232f, -118f, 0f);
so.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(item);
EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
EditorSceneManager.SaveOpenScenes();
sb.AppendLine("ammo=" + so.FindProperty("ammoPosition").vector3Value);
sb.ToString()
