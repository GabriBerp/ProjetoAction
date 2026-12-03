using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;

var sb = new StringBuilder();
var hand = Object.FindAnyObjectByType<PlayerHand>();
var canvas = GameObject.Find("Canvas").transform;

// 4 itens na sacola
var nail = Object.FindObjectsByType<SwingWeapon>(FindObjectsInactive.Include).FirstOrDefault(w => w.gameObject.name == "Nail");
var stick = Object.FindObjectsByType<SwingWeapon>(FindObjectsInactive.Include).FirstOrDefault(w => w.gameObject.name == "Stick");
if (nail != null) hand.Bag.TryStore(nail.GetComponent<Pickable>());
if (stick != null) hand.Bag.TryStore(stick.GetComponent<Pickable>());
foreach (var c in Object.FindObjectsByType<Consumable>(FindObjectsInactive.Include).Take(2)) hand.Bag.TryStore(c.GetComponent<Pickable>());

var gun = Object.FindObjectsByType<Gun>(FindObjectsInactive.Include).FirstOrDefault();
if (gun != null) hand.RestoreHeld(gun.GetComponent<Pickable>());
hand.GetComponent<Health>().ReceberDano(10);

var bagContent = canvas.Find("BagUI/Conteudo");
sb.AppendLine("bag slots=" + bagContent.childCount + " first=" + (bagContent.childCount > 0 ? bagContent.GetChild(0).localPosition.ToString("F1") : "-"));
sb.AppendLine("itemUI=" + canvas.Find("ItemUI/Conteudo").gameObject.activeSelf + " ammo='" + canvas.Find("ItemUI/Conteudo/Municao").GetComponent<TextMeshProUGUI>().text + "'");
ScreenCapture.CaptureScreenshot("ui_final3.png");
sb.ToString()
