using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Save do jogo inteiro.
//
// O snapshot é tirado de um conjunto fixo de objetos da cena (vida, itens, portas de enigma e
// enigmas) identificados pelo caminho na hierarquia. Carregar um save recarrega a cena e
// reaplica o snapshot: assim objetos destruídos (caixas, cristais) voltam e a IA reinicia limpa.
public static class SaveSystem
{
    public const int MaxSlots = 5;

    private const string FolderName = "ProjetoAction";
    private const string FileName = "saves.json";

    // Portas que registram o jogo na primeira passagem (igualdade exata, sem "ventilacao1"...).
    private static readonly HashSet<string> AutoSaveDoors = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "geladeira", "fogao", "ventilacao", "chefao"
    };

    private static readonly List<SaveSlotData> slots = new List<SaveSlotData>();
    private static readonly Dictionary<string, GameObject> index = new Dictionary<string, GameObject>();
    private static readonly List<string> tracked = new List<string>();
    private static readonly HashSet<string> autoSavedDoors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private static bool loaded;

    public static event Action Changed;

    public static bool HasSave
    {
        get { EnsureLoaded(); return slots.Count > 0; }
    }

    public static int Count
    {
        get { EnsureLoaded(); return slots.Count; }
    }

    public static IReadOnlyList<SaveSlotData> Slots
    {
        get { EnsureLoaded(); return slots; }
    }

    public static SaveSlotData SlotAt(int i)
    {
        EnsureLoaded();
        return i >= 0 && i < slots.Count ? slots[i] : null;
    }

    // Sem domain reload os statics sobreviveriam entre sessões de Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        slots.Clear();
        index.Clear();
        tracked.Clear();
        autoSavedDoors.Clear();
        loaded = false;
        Changed = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        RebuildIndex();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RebuildIndex();
        TransitionDoor.ClearBusy();
    }

    // ---------------------------------------------------------------- gravação automática

    /// <summary>Chamado pelo TransitionDoor quando o jogador é colocado no ArrivalPoint.</summary>
    public static bool TryAutoSave(string doorId, Vector3 arrivalPoint)
    {
        if (string.IsNullOrEmpty(doorId)) return false;

        string key = Normalize(doorId);
        if (!AutoSaveDoors.Contains(key)) return false;

        // "Primeira vez" por caminhada: um save por porta, até carregar outro save.
        if (!autoSavedDoors.Add(key)) return false;

        EnsureLoaded();

        try
        {
            Push(Capture(true, DoorLabel(key)));
            Debug.Log($"Save automático: porta '{doorId}' em {arrivalPoint}.");
            return true;
        }
        catch (Exception e)
        {
            // Nunca deixar uma falha de save matar a transição (o jogador ficaria preso).
            autoSavedDoors.Remove(key);
            Debug.LogError($"SaveSystem: falha no save automático ({e.Message}).");
            return false;
        }
    }

    public static SaveSlotData SaveManual(string label)
    {
        EnsureLoaded();

        try
        {
            var data = Capture(false, string.IsNullOrEmpty(label) ? "Mesa da cozinha" : label);
            Push(data);
            Debug.Log($"Save manual: {data.label}.");
            return data;
        }
        catch (Exception e)
        {
            Debug.LogError($"SaveSystem: falha no save manual ({e.Message}).");
            return null;
        }
    }

    private static void Push(SaveSlotData data)
    {
        if (data == null) return;

        slots.Insert(0, data);
        while (slots.Count > MaxSlots)
            slots.RemoveAt(slots.Count - 1);

        Write();
        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- captura

    private static SaveSlotData Capture(bool automatic, string label)
    {
        var data = new SaveSlotData
        {
            id = Guid.NewGuid().ToString("N"),
            savedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
            savedAtTicks = DateTime.Now.Ticks,
            automatic = automatic,
            label = label,
            scene = SceneManager.GetActiveScene().name
        };

        data.visitedDoors.AddRange(autoSavedDoors);

        var look = UnityEngine.Object.FindAnyObjectByType<PlayerLook>();
        Transform playerRoot = look != null ? look.transform : null;

        // Jogador
        if (playerRoot != null)
        {
            var health = playerRoot.GetComponent<Health>();
            var hand = playerRoot.GetComponentInChildren<PlayerHand>();

            data.player.position = playerRoot.position;
            data.player.yaw = look.Yaw;
            data.player.health = health != null ? health.Current : 1;

            if (hand != null)
            {
                var held = hand.Held as Component;
                if (held != null) data.player.heldId = IdOf(held.transform);

                var bag = hand.Bag;
                if (bag != null)
                    foreach (var item in bag.StoredOrder())
                    {
                        var c = item as Component;
                        if (c != null) data.player.backpack.Add(IdOf(c.transform));
                    }
            }
        }

        // Mundo
        foreach (string id in tracked)
        {
            if (!index.TryGetValue(id, out var go)) continue;

            if (go == null)
            {
                data.destroyed.Add(id);
                continue;
            }

            Transform t = go.transform;
            if (playerRoot != null && (t == playerRoot || t.IsChildOf(playerRoot)))
                continue;   // o que está no corpo do jogador vive no bloco dele

            if (go.TryGetComponent(out Health health))
            {
                data.healths.Add(new HealthSave
                {
                    id = id,
                    position = t.position,
                    rotation = t.rotation,
                    active = go.activeSelf,
                    dead = health.IsDead,
                    current = health.Current
                });
            }

            if (go.TryGetComponent(out Pickable pickable))
            {
                data.pickables.Add(new PickableSave
                {
                    id = id,
                    position = t.position,
                    rotation = t.rotation,
                    active = go.activeSelf,
                    holder = HolderOf(t)
                });
            }

            if (go.TryGetComponent(out DoorPuzzle door))
                data.doors.Add(new DoorSave { id = id, opened = door.IsOpened });

            if (go.TryGetComponent(out CuboPuzzleManager cubo))
                data.puzzles.Add(new PuzzleSave { id = id, solved = cubo.IsSolved });

            if (go.TryGetComponent(out IcePuzzle ice))
                data.puzzles.Add(new PuzzleSave { id = id, solved = ice.Completed, remaining = ice.Remaining });
        }

        return data;
    }

    private static string HolderOf(Transform t)
    {
        for (Transform p = t.parent; p != null; p = p.parent)
        {
            if (p.TryGetComponent(out EnemyAttack attack))
                return "enemy:" + IdOf(attack.transform);

            if (p.TryGetComponent(out CuboGrabber grabber))
                return "dock:" + IdOf(grabber.transform);

            if (p.TryGetComponent(out PlayerHand _))
                return "player";
        }

        return "";
    }

    // ---------------------------------------------------------------- aplicação

    /// <summary>Reaplica um snapshot. Chamado pela SaveLoader logo depois de recarregar a cena.</summary>
    public static void Apply(SaveSlotData data)
    {
        if (data == null) return;

        RebuildIndex();
        TransitionDoor.ClearBusy();

        autoSavedDoors.Clear();
        if (data.visitedDoors != null)
            foreach (var d in data.visitedDoors) autoSavedDoors.Add(d);

        if (data.destroyed != null)
            foreach (var id in data.destroyed)
                if (index.TryGetValue(id, out var go) && go != null)
                    go.SetActive(false);

        if (data.healths != null)
            foreach (var h in data.healths) ApplyHealth(h);

        // Os itens precisam voltar ao chão antes de qualquer mão/suporte pegá-los de novo.
        if (data.pickables != null)
            foreach (var p in data.pickables) ApplyPickable(p);

        if (data.doors != null)
            foreach (var d in data.doors)
                if (index.TryGetValue(d.id, out var go) && go != null && go.TryGetComponent(out DoorPuzzle door))
                    door.RestoreOpened(d.opened);

        if (data.puzzles != null)
            foreach (var p in data.puzzles)
            {
                if (!index.TryGetValue(p.id, out var go) || go == null) continue;

                if (go.TryGetComponent(out CuboPuzzleManager cubo)) cubo.RestoreSolved(p.solved);
                if (go.TryGetComponent(out IcePuzzle ice)) ice.RestoreRemaining(p.remaining);
            }

        ApplyPlayer(data.player);
    }

    private static void ApplyHealth(HealthSave s)
    {
        if (s == null || string.IsNullOrEmpty(s.id)) return;
        if (!index.TryGetValue(s.id, out var go) || go == null) return;

        if (s.dead)
        {
            go.SetActive(false);
            return;
        }

        var health = go.GetComponent<Health>();
        if (health == null) return;

        go.SetActive(true);

        var t = go.transform;
        var agent = go.GetComponent<NavMeshAgent>();
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.Warp(s.position);
            t.rotation = s.rotation;
        }
        else
        {
            t.SetPositionAndRotation(s.position, s.rotation);
        }

        var rb = go.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        health.RestoreCurrent(s.current);
        go.SetActive(s.active);
    }

    private static void ApplyPickable(PickableSave s)
    {
        if (s == null || string.IsNullOrEmpty(s.id)) return;
        if (!index.TryGetValue(s.id, out var go) || go == null) return;

        var pickable = go.GetComponent<Pickable>();
        if (pickable == null) return;

        // Solta do suporte/mão que o estado inicial da cena tenha deixado.
        if (pickable.IsHeld)
        {
            pickable.Drop(Vector3.zero);
        }
        else
        {
            var grabber = ParentComponent<CuboGrabber>(pickable.transform);
            if (grabber != null)
            {
                grabber.Release(pickable);
                pickable.transform.SetParent(null, true);
            }
        }

        go.SetActive(true);

        var rb = go.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = s.position;
            rb.rotation = s.rotation;
        }

        go.transform.SetPositionAndRotation(s.position, s.rotation);

        if (string.IsNullOrEmpty(s.holder))
        {
            // Volta ao estado de atividade salvo (item escondido continua escondido).
            go.SetActive(s.active);
            return;
        }

        if (s.holder.StartsWith("dock:", StringComparison.Ordinal))
        {
            if (index.TryGetValue(s.holder.Substring(5), out var dockGo) && dockGo != null
                && dockGo.TryGetComponent(out CuboGrabber dock))
                dock.RestoreDock(pickable);
        }
        else if (s.holder.StartsWith("enemy:", StringComparison.Ordinal))
        {
            if (index.TryGetValue(s.holder.Substring(6), out var enemyGo) && enemyGo != null
                && enemyGo.TryGetComponent(out EnemyAttack attack))
                attack.Equip(pickable);
        }
    }

    private static void ApplyPlayer(PlayerSave s)
    {
        if (s == null) return;

        var look = UnityEngine.Object.FindAnyObjectByType<PlayerLook>();
        if (look == null) return;

        Transform root = look.transform;
        var rb = root.GetComponent<Rigidbody>();
        var health = root.GetComponent<Health>();
        var motor = root.GetComponent<CharacterMotor>();
        var hand = root.GetComponentInChildren<PlayerHand>();

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = s.position;
        }

        root.SetPositionAndRotation(s.position, Quaternion.Euler(0f, s.yaw, 0f));
        Physics.SyncTransforms();

        if (health != null) health.RestoreCurrent(s.health);
        if (motor != null) motor.Locked = false;

        look.ResetLook(s.yaw);
        look.enabled = true;

        if (hand == null) return;

        var bag = hand.Bag;
        if (bag != null)
        {
            var items = new List<IPickable>();
            if (s.backpack != null)
                foreach (var id in s.backpack)
                {
                    if (!index.TryGetValue(id, out var itemGo) || itemGo == null) continue;
                    if (itemGo.TryGetComponent(out Pickable p)) items.Add(p);
                }

            bag.RestoreStored(items);
        }

        if (!string.IsNullOrEmpty(s.heldId)
            && index.TryGetValue(s.heldId, out var heldGo) && heldGo != null
            && heldGo.TryGetComponent(out Pickable held))
            hand.RestoreHeld(held);
    }

    // ---------------------------------------------------------------- índice da cena

    private static void RebuildIndex()
    {
        index.Clear();
        tracked.Clear();

        var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
        foreach (var t in all)
        {
            if (!IsTrackable(t.gameObject)) continue;

            string id = IdOf(t);
            if (index.ContainsKey(id)) continue;

            index[id] = t.gameObject;
            tracked.Add(id);
        }
    }

    private static bool IsTrackable(GameObject go)
    {
        return go.TryGetComponent(out Health _)
            || go.TryGetComponent(out Pickable _)
            || go.TryGetComponent(out DoorPuzzle _)
            || go.TryGetComponent(out IceCrystal _)
            || go.TryGetComponent(out CuboGrabber _)
            || go.TryGetComponent(out CuboPuzzleManager _)
            || go.TryGetComponent(out IcePuzzle _);
    }

    // Caminho estável na hierarquia. Irmãos com o mesmo nome recebem o índice para desambiguar.
    private static string IdOf(Transform t)
    {
        var parts = new List<string>();
        for (Transform current = t; current != null; current = current.parent)
        {
            string name = current.name;
            Transform parent = current.parent;
            if (parent != null)
            {
                int count = 0;
                int at = 0;
                for (int i = 0; i < parent.childCount; i++)
                {
                    Transform child = parent.GetChild(i);
                    if (child.name != name) continue;
                    if (child == current) at = count;
                    count++;
                }
                if (count > 1) name += "#" + at;
            }
            parts.Add(name);
        }

        var sb = new StringBuilder();
        for (int i = parts.Count - 1; i >= 0; i--)
        {
            sb.Append(parts[i]);
            if (i > 0) sb.Append('/');
        }
        return sb.ToString();
    }

    private static T ParentComponent<T>(Transform t) where T : Component
    {
        for (Transform p = t.parent; p != null; p = p.parent)
            if (p.TryGetComponent(out T found)) return found;
        return null;
    }

    // ---------------------------------------------------------------- disco

    private static string SavePath =>
        Path.Combine(Application.persistentDataPath, FolderName, FileName);

    private static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;

        try
        {
            if (!File.Exists(SavePath)) return;

            var file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(SavePath));
            if (file == null || file.slots == null) return;

            slots.Clear();
            foreach (var slot in file.slots)
                if (slot != null) slots.Add(slot);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"SaveSystem: não foi possível ler os saves ({e.Message}).");
        }
    }

    private static void Write()
    {
        try
        {
            string path = SavePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(new SaveFile { slots = slots }, true));

            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }
        catch (Exception e)
        {
            Debug.LogError($"SaveSystem: falha ao gravar o save ({e.Message}).");
        }
    }

    // ---------------------------------------------------------------- nomes

    private static string Normalize(string value)
    {
        string lower = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(lower.Length);

        foreach (char c in lower)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);

        return sb.ToString();
    }

    private static string DoorLabel(string key) => key switch
    {
        "geladeira" => "Geladeira",
        "fogao" => "Fogão",
        "ventilacao" => "Ventilação",
        "chefao" => "Chefão",
        _ => "Porta"
    };
}
