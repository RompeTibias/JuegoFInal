using System.Collections.Generic;
using UnityEngine;

public class Respawn : MonoBehaviour
{
    [Header("Player")]
    public Transform player;

    [Header("Respawn")]
    public List<Transform> respawnPoints;
    public float fallThresholdY = 1.25f;

    Transform currentRespawnPoint;
    Checkpoint currentCheckpoint;

    void Start()
    {
        if (respawnPoints != null && respawnPoints.Count > 0)
            currentRespawnPoint = respawnPoints[0];
    }

    void Update()
    {
        if (player == null || currentRespawnPoint == null) return;

        if (player.position.y <= fallThresholdY)
        {
            Debug.Log("Player fell below threshold, respawning...");
            RespawnPlayer();
        }
    }

    // NUEVO: recibe también el checkpoint
    public void SetRespawnPoint(Transform newPoint, Checkpoint checkpoint)
    {
        // desactivar visual del anterior
        if (currentCheckpoint != null)
            currentCheckpoint.SetActive(false);

        if (!respawnPoints.Contains(newPoint))
            respawnPoints.Add(newPoint);

        currentRespawnPoint = newPoint;
        currentCheckpoint = checkpoint;
        currentCheckpoint.SetActive(true);
    }

    void RespawnPlayer()
    {
        FPSController fps = player.GetComponent<FPSController>();
        if (fps != null)
        {
            fps.ResetPosition(currentRespawnPoint.position);
        }
        else
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.enabled = false;
                player.position = currentRespawnPoint.position;
                player.rotation = currentRespawnPoint.rotation;
                cc.enabled = true;
            }
            else
            {
                player.position = currentRespawnPoint.position;
                player.rotation = currentRespawnPoint.rotation;
            }
        }
    }
}
