using Unity.Cinemachine;
using Unity.Netcode;
using UnityEngine;

// Liga camera, input e fisica do rato apenas no dono do objeto.
// O servidor guarda uma copia cinematica dos jogadores remotos: a posicao deles
// chega pelo NetworkTransform com autoridade do dono (Owner), nao por fisica local.
public class PlayerNetworkGate : NetworkBehaviour
{
    [SerializeField] private CinemachineCamera viewRig;
    [SerializeField] private PlayerLook look;
    [SerializeField] private PlayerMoveInput moveInput;
    [SerializeField] private PlayerHand hand;
    [SerializeField] private CharacterMotor motor;
    [SerializeField] private Rigidbody body;
    [SerializeField] private PlayerDeathSequence deathSequence;

    public override void OnNetworkSpawn()
    {
        ApplyOwnership(IsOwner);

        // A pose vale em todo lado: o dono tem autoridade do transform e nao herdaria
        // a posicao que o servidor aplicou na copia dele.
        PlaceAtSpawn();

        Debug.Log($"[rede] jogador {OwnerClientId} spawnado (dono local: {IsOwner}, pos {transform.position.x:F2},{transform.position.z:F2})");
    }

    private Camera ownCamera;
    private AudioListener ownListener;

    private void ApplyOwnership(bool owner)
    {
        if (viewRig != null) viewRig.enabled = owner;
        if (look != null) look.enabled = owner;
        if (moveInput != null) moveInput.enabled = owner;
        if (hand != null) hand.enabled = owner;

        // Duas cameras e dois ouvintes na cena tornam Camera.main e o audio ambiguos:
        // cada processo so renderiza e escuta pelo corpo que controla.
        if (ownCamera == null) ownCamera = GetComponentInChildren<Camera>(true);
        if (ownListener == null) ownListener = GetComponentInChildren<AudioListener>(true);
        if (ownCamera != null) ownCamera.enabled = owner;
        if (ownListener != null) ownListener.enabled = owner;

        if (motor != null)
        {
            motor.enabled = owner;
            motor.Locked = !owner;
        }

        if (body != null)
        {
            body.isKinematic = !owner;
            if (!owner)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }
    }

    private void PlaceAtSpawn()
    {
        var point = NetworkSpawnPoint.First;
        if (point == null) return;

        // OwnerClientId tambem e o assento: cada jogador nasce num lugar proprio.
        Vector3 seat = point.SeatPosition((int)OwnerClientId);

        transform.SetPositionAndRotation(seat, point.Rotation);
        if (body != null) body.position = seat;

        // O respawn usa a mesma pose em que o jogador nasceu, e nao a origem do prefab.
        if (deathSequence == null) deathSequence = GetComponent<PlayerDeathSequence>();
        if (deathSequence != null) deathSequence.SetSpawnPose(seat, point.Rotation);
    }
}
