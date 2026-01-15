using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;


public class Boton : MonoBehaviour
{
    public GameObject panel;
    public GameObject panel2;
    public GameObject panel3;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
    }
    public void PanelOne()
    {
        panel.SetActive(true);
        panel2.SetActive(false);
        panel3.SetActive(false);
    }
    public void PanelTwo()
    {
        panel.SetActive(false);
        panel2.SetActive(true);
        panel3.SetActive(false);
    }
    public void PanelThree()
    {
        panel.SetActive(false);
        panel2.SetActive(false);
        panel3.SetActive(true);
    }

    public void ChangeScene()
    {
        SceneManager.LoadScene("Juego");
    }
}
