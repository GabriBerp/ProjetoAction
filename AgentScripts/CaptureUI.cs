using System.Linq;
using System.Text;
using UnityEngine;

var sb = new StringBuilder();
var hand = Object.FindAnyObjectByType<PlayerHand>();
var stick = Object.FindObjectsByType<SwingWeapon>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(w => w.gameObject.name == "Stick");
if (stick != null) hand.RestoreHeld(stick.GetComponent<Pickable>());
ScreenCapture.CaptureScreenshot("ui_check.png");
sb.AppendLine("captura pedida; stick=" + (stick != null));
sb.ToString()
