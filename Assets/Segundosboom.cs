using UnityEngine;

public class Segundosboom : MonoBehaviour
{
    float segundos = 5f;
    GameObject este;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        este = this.gameObject;
    }

    // Update is called once per frame
    void Update()
    {
        if (segundos > 0)
        {
            segundos -= Time.deltaTime;
        }
        else
        {
            Destroy(este);
        }
    }
}
