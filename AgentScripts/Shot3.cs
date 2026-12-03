using System.Linq;
using System.Text;
using UnityEngine;

var sb = new StringBuilder();
var hand = Object.FindAnyObjectByType<PlayerHand>();

var gun = Object.FindObjectsByType<Gun>(FindObjectsInactive.Include).FirstOrDefault();
if (gun != null) hand.RestoreHeld(gun.GetComponent<Pickable>());
hand.GetComponent<Health>().ReceberDano(10);

var bagContent = GameObject.Find("Canvas").transform.Find("BagUI/Conteudo");
sb.AppendLine("slots=" + bagContent.childCount);
for (int i = 0; i < Mathf.Min(3, bagContent.childCount); i++)
    sb.AppendLine("slot" + (i + 1) + " local=" + bagContent.GetChild(i).localPosition.ToString("F1"));

ScreenCapture.CaptureScreenshot("ui_check3.png");
sb.ToString()
