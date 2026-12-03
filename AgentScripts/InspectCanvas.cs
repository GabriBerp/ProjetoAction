using System.Text;
using UnityEngine;
using UnityEngine.UI;

var sb = new StringBuilder();
var canvas = GameObject.Find("Canvas");
if (canvas == null) { sb.AppendLine("sem Canvas"); return sb.ToString(); }

var c = canvas.GetComponent<Canvas>();
sb.AppendLine("Canvas mode=" + c.renderMode + " camera=" + (c.worldCamera != null ? c.worldCamera.name : "null") + " planeDistance=" + c.planeDistance + " sortingOrder=" + c.sortingOrder);
var rt = canvas.GetComponent<RectTransform>();
sb.AppendLine("Canvas localPos=" + rt.localPosition + " scale=" + rt.localScale + " size=" + rt.sizeDelta);

void Dump(Transform t, int depth)
{
    string indent = new string(' ', depth * 2);
    string extra = "";
    var r = t as RectTransform;
    if (r != null) extra += " rect=" + r.sizeDelta + " anchor=" + r.anchorMin + "/" + r.anchorMax + " pivot=" + r.pivot;
    var rend = t.GetComponent<Renderer>();
    if (rend != null) extra += " meshBounds=" + rend.bounds.size + " mat=" + (rend.sharedMaterial != null ? rend.sharedMaterial.name : "null");
    var img = t.GetComponent<Image>();
    if (img != null) extra += " Image color=" + img.color;
    var tmp = t.GetComponent<TMPro.TMP_Text>();
    if (tmp != null) extra += " TMP='" + tmp.text + "'";
    sb.AppendLine(indent + t.name + " active=" + t.gameObject.activeSelf + " localPos=" + t.localPosition + " localScale=" + t.localScale + extra);
    foreach (Transform child in t) Dump(child, depth + 1);
}

Dump(canvas.transform, 0);
sb.ToString()
