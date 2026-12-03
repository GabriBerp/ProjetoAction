using System.Text;
using UnityEngine;
var sb = new StringBuilder();
var canvas = GameObject.Find("Canvas");
var rt = canvas.GetComponent<RectTransform>();
sb.AppendLine("scale=" + rt.lossyScale.x.ToString("R") + ", " + rt.lossyScale.y.ToString("R") + ", " + rt.lossyScale.z.ToString("R"));
sb.AppendLine("canvas pos=" + rt.position.ToString("F4"));
foreach (Transform t in rt)
{
    if (t.name == "Crossair") continue;
    sb.AppendLine(t.name + " world=" + t.position.ToString("F5") + " lossy=" + t.lossyScale.ToString("F5"));
    foreach (Transform ch in t)
    {
        var rend = ch.GetComponent<Renderer>();
        sb.AppendLine("  " + ch.name + " world=" + ch.position.ToString("F5") + " lossy=" + ch.lossyScale.ToString("F5") + " rend=" + (rend != null ? rend.enabled + "/" + (rend.sharedMaterial != null ? rend.sharedMaterial.name : "semMat") : "semRenderer"));
    }
}
var cam = Camera.main;
sb.AppendLine("cam pos=" + cam.transform.position.ToString("F4") + " near=" + cam.nearClipPlane);
sb.AppendLine("screen=" + Screen.width + "x" + Screen.height);
sb.ToString()
