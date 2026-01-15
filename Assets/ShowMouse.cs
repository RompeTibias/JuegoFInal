using UnityEngine;

public class ShowMouse : MonoBehaviour
{
    void Start()
    {
        Cursor.lockState = CursorLockMode.None; // que no esté bloqueado
        Cursor.visible = true;                  // que sea visible
    }
}
