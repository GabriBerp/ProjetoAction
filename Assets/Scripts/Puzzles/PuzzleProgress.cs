using System;
using System.Collections.Generic;
using UnityEngine;

// Registro global dos enigmas resolvidos. Os enigmas avisam por PuzzleFlagEmitter;
// as portas perguntam por HasAll antes de deixar passar.
public static class PuzzleProgress
{
    public const string Geladeira = "geladeira";
    public const string Fogao = "fogao";

    private static readonly HashSet<string> completed = new HashSet<string>();

    public static event Action<string> Completed;

    // Sem domain reload o static sobreviveria entre sessoes de Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        completed.Clear();
        Completed = null;
    }

    public static bool IsComplete(string id)
    {
        return !string.IsNullOrEmpty(id) && completed.Contains(id);
    }

    public static bool HasAll(params string[] ids)
    {
        if (ids == null) return true;

        foreach (var id in ids)
        {
            if (string.IsNullOrEmpty(id)) continue;
            if (!completed.Contains(id)) return false;
        }

        return true;
    }

    // Idempotente: completar duas vezes nao reemite o evento.
    public static void Complete(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        if (!completed.Add(id)) return;

        Completed?.Invoke(id);
    }

    public static void Reset()
    {
        completed.Clear();
    }
}
