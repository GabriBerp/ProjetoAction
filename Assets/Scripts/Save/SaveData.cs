using System;
using System.Collections.Generic;
using UnityEngine;

// Formato persistido dos saves. JsonUtility só enxerga campos públicos de tipos [Serializable].
[Serializable]
public class SaveFile
{
    public int version = 1;
    public List<SaveSlotData> slots = new List<SaveSlotData>();
}

// Um registro completo do jogo: jogador, mundo, itens, enigmas e portas.
[Serializable]
public class SaveSlotData
{
    public string id;
    public string savedAt;        // texto mostrado no painel (dd/MM/yyyy HH:mm)
    public long savedAtTicks;
    public bool automatic;        // true = estação de passagem, false = mesa da cozinha
    public string label;          // "Geladeira", "Mesa da cozinha"...
    public string scene;
    public int cutsceneMilestones = -1;

    public PlayerSave player = new PlayerSave();
    public List<HealthSave> healths = new List<HealthSave>();
    public List<PickableSave> pickables = new List<PickableSave>();
    public List<DoorSave> doors = new List<DoorSave>();
    public List<PuzzleSave> puzzles = new List<PuzzleSave>();
    public List<string> destroyed = new List<string>();
    public List<string> visitedDoors = new List<string>();

    public string KindLabel => automatic ? "automático" : "manual";
}

[Serializable]
public class PlayerSave
{
    public bool hasSkin;
    public int skinIndex;
    public Vector3 position;
    public float yaw;
    public int health;
    public string heldId;                              // item na boca (pode ser vazio)
    public List<string> backpack = new List<string>(); // base -> topo da sacola LIFO
}

[Serializable]
public class HealthSave
{
    public string id;
    public Vector3 position;
    public Quaternion rotation;
    public bool active;
    public bool dead;
    public int current;
}

[Serializable]
public class PickableSave
{
    public bool hasAmmo;
    public int ammo;
    public int reserveAmmo;
    public bool hasDurability;
    public int durability;
    public string id;
    public Vector3 position;
    public Quaternion rotation;
    public bool active;
    public string holder;   // "" solto, "dock:<id>" encaixado, "enemy:<id>" na mão de um inimigo
}

[Serializable]
public class DoorSave
{
    public string id;
    public bool opened;
}

[Serializable]
public class PuzzleSave
{
    public string id;
    public bool solved;
    public int remaining;
}
