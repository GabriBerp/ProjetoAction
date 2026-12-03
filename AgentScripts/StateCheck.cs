using System.Linq;
using System.Text;
using UnityEngine;

var sb = new StringBuilder();
var cam = Camera.main;
var hand = Object.FindAnyObjectByType<PlayerHand>();
var hp = hand.GetComponent<Health>();
sb.AppendLine("timeScale=" + Time.timeScale + " hp=" + hp.Current + "/" + hp.Max);
sb.AppendLine("cam pos=" + cam.transform.position.ToString("F2") + " rot=" + cam.transform.eulerAngles.ToString("F2"));
var canvas = GameObject.Find("Canvas");
sb.AppendLine("canvas ativo=" + canvas.activeInHierarchy + " camera=" + (canvas.GetComponent<Canvas>().worldCamera != null ? canvas.GetComponent<Canvas>().worldCamera.name : "null") + " modo=" + canvas.GetComponent<Canvas>().renderMode + " plane=" + canvas.GetComponent<Canvas>().planeDistance);
var faders = Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsInactive.Include).Where(i => i.gameObject.name.ToLower().Contains("fade")).ToArray();
foreach (var f in faders) sb.AppendLine("fader " + f.gameObject.name + " ativo=" + f.gameObject.activeInHierarchy + " cor=" + f.color);
sb.AppendLine("death? " + (hp.Current <= 0));
sb.ToString()
