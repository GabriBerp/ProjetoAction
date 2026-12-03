using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;

var sb = new StringBuilder();
var cam = Camera.main;
var canvas = GameObject.Find("Canvas");
Transform Find(string n) => canvas.transform.Find(n);

// Vida depois do dano de 10
var health = Find("HealthUI");
int white = 0, black = 0;
foreach (Transform rat in health)
{
    var r = rat.GetComponentInChildren<Renderer>();
    if (r == null) continue;
    var c = r.sharedMaterial.GetColor("_BaseColor");
    if (c.r > 0.5f) white++; else black++;
}
sb.AppendLine("vida agora: brancos=" + white + " pretos=" + black);

var hand = Object.FindAnyObjectByType<PlayerHand>();
var nail = Object.FindObjectsByType<SwingWeapon>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(w => w.gameObject.name == "Nail");
var gun = Object.FindObjectsByType<Gun>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();

// ItemUI com arma
var itemUI = Find("ItemUI");
hand.RestoreHeld(nail.GetComponent<Pickable>());
var content = itemUI.Find("Conteudo");
var bar = content.Find("Barra");
var fill = bar.Find("Durabilidade");
sb.AppendLine("arma: content=" + content.gameObject.activeSelf + " barra=" + bar.gameObject.activeSelf + " fillX=" + fill.localScale.x.ToString("F1") + " vp=" + cam.WorldToViewportPoint(fill.position).ToString("F3"));

nail.ApplyThrowWear(); // 15 -> 11
var fill2 = content.Find("Barra/Durabilidade");
sb.AppendLine("arma apos desgaste: fillX=" + fill2.localScale.x.ToString("F1"));

// Solta e guarda: BagUI deve aparecer com 1 slot
hand.RestoreHeld(null);
hand.Bag.TryStore(nail.GetComponent<Pickable>());
var bagContent = Find("BagUI").Find("Conteudo");
sb.AppendLine("saco: content=" + bagContent.gameObject.activeSelf + " slots=" + bagContent.childCount);
if (bagContent.childCount > 0)
{
    var s0 = bagContent.GetChild(0);
    sb.AppendLine("saco slot1 local=" + s0.localPosition.ToString("F1") + " vp=" + cam.WorldToViewportPoint(s0.position).ToString("F3"));
}

// ItemUI com arma de fogo
hand.RestoreHeld(gun.GetComponent<Pickable>());
var ammo = content.Find("Municao").GetComponent<TextMeshProUGUI>();
var name = content.Find("Nome").GetComponent<TextMeshProUGUI>();
sb.AppendLine("arma de fogo: barra=" + bar.gameObject.activeSelf + " municao='" + ammo.text + "' ativa=" + ammo.gameObject.activeSelf + " vp=" + cam.WorldToViewportPoint(ammo.transform.position).ToString("F3"));

hand.RestoreHeld(null);
sb.AppendLine("mao vazia: content=" + content.gameObject.activeSelf);
sb.ToString()
