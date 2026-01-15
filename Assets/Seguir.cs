using UnityEngine;

public class Seguir : MonoBehaviour
{
    public Transform giantHead;    // Transform o hueso principal de la cabeza gigante
    public Transform character;    // Personaje pequeño
    public float rotationSpeed = 3f;

    void LateUpdate()
    {
        if (giantHead == null || character == null) return;

        Vector3 dir = (character.position - giantHead.position).normalized;

        // Si quieres que la cabeza solo gire en Y (como un busto fijo en el suelo):
        // dir.y = 0f;  // comenta esto si quieres que incline hacia arriba/abajo

        if (dir.sqrMagnitude < 0.0001f) return;

        Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
        giantHead.rotation = Quaternion.Slerp(
            giantHead.rotation,
            targetRot,
            rotationSpeed * Time.deltaTime
        );
    }
}
