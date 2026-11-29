using System;
using UnityEngine;

// Enigma do fogao. Stub da Fase 1: a logica das bocas entra depois, mas o gancho de
// conclusao ja existe para a porta da ventilacao poder exigir a flag "fogao".
public class FogaoEnigma : MonoBehaviour
{
    [SerializeField] private bool startSolved;

    private bool solved;

    public event Action Resolved;

    public bool IsSolved => solved;

    private void Start()
    {
        if (startSolved) Resolve();
    }

    // Chamavel por botao do Inspector, por evento do forno ou por codigo.
    public void Resolve()
    {
        if (solved) return;
        solved = true;

        Resolved?.Invoke();
    }
}
