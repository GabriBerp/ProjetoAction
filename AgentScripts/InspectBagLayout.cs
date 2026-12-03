using System.Text;
using UnityEngine;

var sb = new StringBuilder();
var cam = Camera.main;
var bagContent = GameObject.Find("Canvas").transform.Find("BagUI/Conteudo");

void Report(Transform t, string label)
{
    var r = t.GetComponent<Renderer>();
    if (r == null) { sb.AppendLine(label + " sem renderer"); return; }
    var b = r.bounds;
    Vector3 a = cam.WorldToViewportPoint(new Vector3(b.min.x, b.max.y, b.center.z));
    Vector3 c = cam.WorldToViewportPoint(new Vector3(b.max.x, b.min.y, b.center.z));
    var mat = r.sharedMaterial;
    string col = mat != null ? (mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor").ToString("F2") : mat.color.ToString("F2")) : "semMat";
    sb.AppendLine(label + " vpMin=" + a.ToString("F3") + " vpMax=" + c.ToString("F3") + " cor=" + col + " ativo=" + r.enabled);
}

for (int i = 0; i < Mathf.Min(3, bagContent.childCount); i++)
{
    var slot = bagContent.GetChild(i);
    sb.AppendLine("Slot" + (i + 1) + " local=" + slot.localPosition.ToString("F1"));
    Report(slot.Find("Moldura"), "  moldura");
    Report(slot.Find("Fundo"), "  fundo");
    for (int j = 2; j < slot.childCount; j++) Report(slot.GetChild(j), "  icone " + slot.GetChild(j).name);
}

// Vista limpa para conferir o desenho
cam.transform.rotation = Quaternion.Euler(-80f, cam.transform.eulerAngles.y, 0f);
ScreenCapture.CaptureScreenshot("ui_sky.png");
sb.ToString()
