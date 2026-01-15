using UnityEngine;
using UnityEngine.Rendering;

public class Shadow : MonoBehaviour
{
    void Awake()
    {
        var rend = GetComponent<Renderer>();
        if (rend != null)
        {
            rend.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
    }
}
