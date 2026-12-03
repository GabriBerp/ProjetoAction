using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

var sb = new StringBuilder();
var canvas = GameObject.Find("Canvas");
var bag = canvas.transform.Find("BagUI").GetComponent<BagUI>();
var so = new SerializedObject(bag);
so.FindProperty("firstSlot").vector3Value = new Vector3(-330f, 108f, 70f);
so.FindProperty("slotSpacing").floatValue = 36f;
so.ApplyModifiedPropertiesWithoutUndo();
EditorUtility.SetDirty(bag);
EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
EditorSceneManager.SaveOpenScenes();
sb.AppendLine("firstSlot=" + so.FindProperty("firstSlot").vector3Value + " spacing=" + so.FindProperty("slotSpacing").floatValue);
sb.ToString()
