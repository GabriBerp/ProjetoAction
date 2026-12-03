using System.Linq;
using System.Text;
using UnityEngine;

var sb = new StringBuilder();
var hand = Object.FindAnyObjectByType<PlayerHand>();
var bag = hand.Bag;

var weapons = Object.FindObjectsByType<SwingWeapon>(FindObjectsInactive.Include).Where(w => w.gameObject.name == "Nail" || w.gameObject.name == "Stick").ToArray();
foreach (var w in weapons) bag.TryStore(w.GetComponent<Pickable>());

var consumables = Object.FindObjectsByType<Consumable>(FindObjectsInactive.Include).Take(2).ToArray();
foreach (var c in consumables) bag.TryStore(c.GetComponent<Pickable>());

var gun = Object.FindObjectsByType<Gun>(FindObjectsInactive.Include).FirstOrDefault();
hand.RestoreHeld(gun.GetComponent<Pickable>());

var hp = hand.GetComponent<Health>();
hp.ReceberDano(10);

var bagContent = GameObject.Find("Canvas").transform.Find("BagUI/Conteudo");
var itemContent = GameObject.Find("Canvas").transform.Find("ItemUI/Conteudo");
sb.AppendLine("bag slots=" + bagContent.childCount + " ativo=" + bagContent.gameObject.activeSelf);
sb.AppendLine("itemUI ativo=" + itemContent.gameObject.activeSelf + " municao='" + itemContent.Find("Municao").GetComponent<TMPro.TextMeshProUGUI>().text + "'");
ScreenCapture.CaptureScreenshot("ui_check2.png");
sb.ToString()
