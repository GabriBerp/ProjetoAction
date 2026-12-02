using System;
using UnityEngine;

// Fica no MESMO GameObject do Animator: o Unity so entrega Animation Events aos scripts dele.
// Os ataques escutam estes eventos C#, entao nao precisam estar junto do Animator.
public class BossAnimationEvents : MonoBehaviour
{
    public event Action TailHitOn;
    public event Action TailHitOff;
    public event Action SpawnAllies;
    public event Action FireMissile;
    public event Action AttackEnd;

    public void AE_TailHitOn() => TailHitOn?.Invoke();
    public void AE_TailHitOff() => TailHitOff?.Invoke();
    public void AE_SpawnAllies() => SpawnAllies?.Invoke();
    public void AE_FireMissile() => FireMissile?.Invoke();
    public void AE_AttackEnd() => AttackEnd?.Invoke();
}
