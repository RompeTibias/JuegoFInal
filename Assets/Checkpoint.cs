using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    [Header("Spawn point (empty hijo)")]
    public Transform spawnPoint;

    [Header("Visual")]
    public MeshRenderer meshRenderer;
    public Material activeMaterial;
    [Tooltip("Índice del material que quieres cambiar")]
    public int highlightMaterialIndex = 0;

    [Header("Final")]
    [Tooltip("Referencia al script FinalReal (puede estar en otro objeto, arrástralo aquí)")]
    public FinalReal finalReal;

    [HideInInspector] public bool isActive;

    Material[] originalMaterials;

    TikTak tikTakScript;

    void Awake()
    {
        if (meshRenderer == null)
            meshRenderer = GetComponentInChildren<MeshRenderer>();

        if (meshRenderer != null)
        {
            originalMaterials = meshRenderer.materials;
        }

        if (spawnPoint == null)
            spawnPoint = transform;
    }

    void Start()
    {
        SetActive(false);

        tikTakScript = FindObjectOfType<TikTak>();
    }

    public void SetActive(bool value)
    {
        isActive = value;

        if (meshRenderer == null || originalMaterials == null) return;

        var mats = meshRenderer.materials;

        if (!isActive)
        {
            meshRenderer.materials = originalMaterials;
            return;
        }

        if (highlightMaterialIndex >= 0 && highlightMaterialIndex < mats.Length && activeMaterial != null)
        {
            mats[highlightMaterialIndex] = activeMaterial;
            meshRenderer.materials = mats;
        }
    }

    public void ActivateCheckpoint(Respawn respawnManager)
    {
        if (respawnManager == null || spawnPoint == null) return;

        respawnManager.SetRespawnPoint(spawnPoint, this);
        Debug.Log("Checkpoint activado: " + name);

        var cpFinal = GetComponent<CheckPointFinal>();

        Debug.Log($"[DEBUG] CheckPointFinal: {(cpFinal != null)}, FinalReal: {(finalReal != null)} en {name}");

        if (cpFinal != null)
        {
            Debug.Log("Este checkpoint también tiene CheckPointFinal: " + name);
            tikTakScript.Finalaaaaa = true;
            cpFinal.ShowMessage();
        }
        if (tikTakScript.Finalaaaaa && finalReal != null)
        {
            Debug.Log("Activando FinalReal desde Checkpoint: " + name);
            finalReal.ActivateFinal();
        }
    }
}
