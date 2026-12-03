using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

var sb = new StringBuilder();
sb.AppendLine("isPlaying=" + Application.isPlaying + " sceneDirty=" + EditorSceneManager.GetActiveScene().isDirty);
sb.AppendLine("scene=" + EditorSceneManager.GetActiveScene().path);
sb.ToString()
