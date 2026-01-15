using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TikTak : MonoBehaviour
{
    [Header("UI")]
    public Image timerImage;      

    [Header("Tiempo (segundos)")]
    public float totalTime = 250f;  
    public bool Finalaaaaa = false;

    float timeRemaining;
    RectTransform rectTransform;
    float initialWidth;

    void Start()
    {
        timeRemaining = totalTime;

        if (timerImage != null)
        {
            rectTransform = timerImage.GetComponent<RectTransform>();

            initialWidth = rectTransform.sizeDelta.x;
        }
    }

    void Update()
    {
        if (timeRemaining > 0f)
        {
            timeRemaining -= Time.deltaTime;
            timeRemaining = Mathf.Max(timeRemaining, 0f);

            if (rectTransform != null)
            {
                float t = timeRemaining / totalTime;

                rectTransform.sizeDelta = new Vector2(initialWidth * t, rectTransform.sizeDelta.y);
            }

            if (timeRemaining <= 0f)
            {
                LoadLoserScene();
            }
        }
    }

    void LoadLoserScene()
    {
        SceneManager.LoadScene("Losser");
    }
}



