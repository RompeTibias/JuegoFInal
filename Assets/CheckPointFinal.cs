using System.Collections;
using TMPro;
using UnityEngine;

public class CheckPointFinal : MonoBehaviour
{
    public TMP_Text text;

    public void ShowMessage()
    {
        if (text != null)
        {
            text.gameObject.SetActive(true);
            text.text = "¡Ahora toca volver!";

            StartCoroutine(HideMessageAfterDelay(3f));
        }
    }

    IEnumerator HideMessageAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (text != null)
        {
            text.gameObject.SetActive(false);
        }
    }
}
