using UnityEngine;
using UnityEngine.InputSystem;

public class TestRuch : MonoBehaviour
{
    public GameManager gameManager;
    public Transform plansza;
    public float predkosc = 3f;

    int ostatniePole = -1;

    void Update()
    {
        if (Keyboard.current.wKey.isPressed)
        {
            transform.position += Vector3.forward * predkosc * Time.deltaTime;
        }
        if (Keyboard.current.sKey.isPressed)
        {
            transform.position += Vector3.back * predkosc * Time.deltaTime;
        }
        if (Keyboard.current.aKey.isPressed)
        {
            transform.position += Vector3.left * predkosc * Time.deltaTime;
        }
        if (Keyboard.current.dKey.isPressed)
        {
            transform.position += Vector3.right * predkosc * Time.deltaTime;
        }

        for (int i = 0; i < 40; i++)
        {
            Bounds b = plansza.Find("Pole " + i).GetComponent<Renderer>().bounds;
            Vector3 p = transform.position;

            if (p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z)
            {
                if (i != ostatniePole)
                {
                    ostatniePole = i;
                    Pole pole = gameManager.PobierzPole(i);
                    Debug.Log("id: " + pole.id + " name: " + pole.name);
                }
            }
        }
    }
}
