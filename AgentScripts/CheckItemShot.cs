using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;

var sb = new StringBuilder();
var hand = Object.FindAnyObjectByType<PlayerHand>();
var canvas = GameObject.Find("Canvas").transform;
var content = canvas.Find("ItemUI/Conteudo");
var ammo = content.Find("Municao").GetComponent<TextMeshProUGUI>();
var nome = content.Find("Nome").GetComponent<TextMeshProUGUI>();
sb.AppendLine("held=" + (hand.Held != null ? (hand.Held as Component).gameObject.name : "null"));
sb.AppendLine("content=" + content.gameObject.activeSelf + " ammoAtiva=" + ammo.gameObject.activeSelf + " ammo='" + ammo.text + "' nomeAtivo=" + nome.gameObject.activeSelf + " nome='" + nome.text + "'");

// Guarda alguns itens para ver os slots
var items = Object.FindObjectsByType<SwingWeapon>(FindObjectsInactive.Include).Where(w => w.gameObject.name == "Nail" || w.gameObject.name == "Stick").Select(w => w.GetComponent<Pickable>()).ToArray();
foreach (var p in items) hand.Bag.TryStore(p);
var cons = Object.FindObjectsByType<Consumable>(FindObjectsInactive.Include).Take(3).Select(c => c.GetComponent<Pickable>()).ToArray();
foreach (var p in cons) hand.Bag.TryStore(p);

var bagContent = canvas.Find("BagUI/Conteudo");
sb.AppendLine("bag slots=" + bagContent.childCount + " ativo=" + bagContent.gameObject.activeSelf);
ScreenCapture.CaptureScreenshot("ui_check4.png");
sb.ToString()
