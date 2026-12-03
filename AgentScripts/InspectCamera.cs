using System.Text;
using UnityEngine;
var sb = new StringBuilder();
var cam = Camera.main;
sb.AppendLine("cam=" + (cam != null ? cam.name : "null") + " near=" + (cam != null ? cam.nearClipPlane : -1) + " far=" + (cam != null ? cam.farClipPlane : -1) + " fov=" + (cam != null ? cam.fieldOfView : -1));
var canvas = GameObject.Find("Canvas");
var c = canvas.GetComponent<Canvas>();
sb.AppendLine("canvas scale=" + canvas.transform.lossyScale + " worldPos=" + canvas.transform.position + " plane=" + c.planeDistance);
sb.AppendLine("canvas layer=" + canvas.layer + " camMask UI=" + ((cam.cullingMask & (1 << 5)) != 0));
foreach (Transform t in canvas.transform) sb.AppendLine(t.name + " layer=" + t.gameObject.layer + " active=" + t.gameObject.activeSelf);
sb.ToString()
