using System.Linq;
using System.Text;
using UnityEngine;

var sb = new StringBuilder();
var cam = Camera.main;
var canvas = GameObject.Find("Canvas").transform;
var content = canvas.Find("BagUI/Conteudo");
var hand = Object.FindAnyObjectByType<PlayerHand>();
sb.AppendLine("itens na bolsa=" + hand.Bag.Items.Count() + " slots=" + content.childCount);

(Vector3 min, Vector3 max, float depth) Rect(Renderer r)
{
    var b = r.bounds;
    Vector3 mn = new Vector3(9f, 9f, 9f), mx = new Vector3(-9f, -9f, -9f);
    for (int i = 0; i < 8; i++)
    {
        var p = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
        var v = cam.WorldToViewportPoint(p);
        mn = Vector3.Min(mn, v); mx = Vector3.Max(mx, v);
    }
    return (mn, mx, cam.WorldToViewportPoint(b.center).z);
}

for (int i = 0; i < content.childCount; i++)
{
    var slot = content.GetChild(i);
    var mol = slot.Find("Moldura").GetComponent<Renderer>();
    var (mn, mx, d) = Rect(mol);
    var icon = slot.childCount > 2 ? slot.GetChild(2).GetComponent<Renderer>() : null;
    string iconInfo = "sem icone";
    if (icon != null)
    {
        var (imn, imx, id) = Rect(icon);
        iconInfo = "icone " + icon.gameObject.name + " vp=" + imn.ToString("F3") + ".." + imx.ToString("F3") + " z=" + id.ToString("F4");
    }
    sb.AppendLine("slot" + (i + 1) + " y=" + slot.localPosition.y.ToString("F0") + " z=" + slot.localPosition.z.ToString("F0") + " vp=" + mn.ToString("F3") + ".." + mx.ToString("F3") + " depth=" + d.ToString("F4") + " | " + iconInfo);
}
sb.ToString()
