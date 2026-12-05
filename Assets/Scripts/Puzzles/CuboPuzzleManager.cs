
using UnityEngine;
using System;

public class CuboPuzzleManager : MonoBehaviour
{
    [SerializeField] private CuboGrabber[] grabbers;

    public bool IsSolved { get; private set; }

    public event Action PuzzleCompleted;

    // Save/load: avisa quem depende do enigma (ex: lava) quando ele volta ja resolvido.
    public event Action SolvedRestored;

    private void OnEnable()
    {
        foreach (var grabber in grabbers)
        {
            if (grabber != null)
                grabber.StateChanged += CheckPuzzle;
        }
    }

    private void OnDisable()
    {
        foreach (var grabber in grabbers)
        {
            if (grabber != null)
                grabber.StateChanged -= CheckPuzzle;
        }
    }

    // Save/load: volta ao estado salvo sem disparar o evento de conclusão de novo.
    public void RestoreSolved(bool solved)
    {
        IsSolved = solved;

        if (solved)
            SolvedRestored?.Invoke();
    }

    private void CheckPuzzle()
    {
        if (IsSolved)
            return;

        foreach (var grabber in grabbers)
        {
            if (grabber == null || !grabber.IsFilled)
                return;
        }

        IsSolved = true;

        Debug.Log("Enigma dos cubos concluído!");
        FeedbackBus.Raise(FeedbackCue.PuzzleCompleted, transform.position);

        PuzzleCompleted?.Invoke();
    }
}
