using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

var sb = new StringBuilder();
var cam = Camera.main;
var canvas = GameObject.Find("Canvas");
sb.AppendLine("play=" + Application.isPlaying);

Transform Find(string n) => canvas != null ? canvas.transform.Find(n) : null;

// HealthUI
var health = Find("HealthUI");
var healthComp = health != null ? health.GetComponent<HealthUI>() : null;
sb.AppendLine("HealthUI ativo=" + (health != null && health.gameObject.activeSelf) + " comp=" + (healthComp != null) + " filhos=" + (health != null ? health.childCount : -1));
if (health != null)
{
    int rats = 0, white = 0, black = 0;
    foreach (Transform rat in health)
    {
        rats++;
        var r = rat.GetComponentInChildren<Renderer>();
        if (r == null) continue;
        var c = r.sharedMaterial.HasProperty("_BaseColor") ? r.sharedMaterial.GetColor("_BaseColor") : r.sharedMaterial.color;
        if (c.r > 0.5f) white++; else black++;
        if (rats <= 2)
        {
            var vp = cam.WorldToViewportPoint(r.bounds.center);
            sb.AppendLine("  " + rat.name + " vp=" + vp.ToString("F3") + " cor=" + c.ToString("F2"));
        }
    }
    sb.AppendLine("  ratos=" + rats + " brancos=" + white + " pretos=" + black);
}

// ItemUI
var item = Find("ItemUI");
if (item != null)
{
    var content = item.Find("Conteudo");
    sb.AppendLine("ItemUI ativo=" + item.gameObject.activeSelf + " conteudo=" + (content != null && content.gameObject.activeSelf));
}

// BagUI
var bag = Find("BagUI");
if (bag != null)
{
    var content = bag.Find("Conteudo");
    int slots = content != null ? content.childCount : -1;
    sb.AppendLine("BagUI ativo=" + bag.gameObject.activeSelf + " conteudo=" + (content != null && content.gameObject.activeSelf) + " slots=" + slots);
}

// Dano para testar o contador
var hand = Object.FindAnyObjectByType<PlayerHand>();
var hp = hand != null ? hand.GetComponent<Health>() : null;
if (hp != null)
{
    sb.AppendLine("vida=" + hp.Current + "/" + hp.Max);
    hp.ReceberDano(10);
}
sb.ToString()
