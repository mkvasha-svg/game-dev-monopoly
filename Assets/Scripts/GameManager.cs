using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public class Pole
{
    public int id;
    public string name;
}

[System.Serializable]
public class ListaPol
{
    public Pole[] pola;
}

public class GameManager : MonoBehaviour
{
    public Transform plansza;
    public Transform[] gracze;
    public TextAsset plikPol;

    ListaPol lista;
    int[] pozycje;
    int aktualnyGracz = 0;

    void Start()
    {
        lista = JsonUtility.FromJson<ListaPol>(plikPol.text);
        pozycje = new int[gracze.Length];

        Debug.Log("Wszyscy gracze stoja na polu: " + lista.pola[0].name);
        Debug.Log("Ruch ma " + gracze[aktualnyGracz].name + " (spacja = rzut kostkami)");
    }

    void Update()
    {
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            int kostka1 = Random.Range(1, 7);
            int kostka2 = Random.Range(1, 7);
            int rzut = kostka1 + kostka2;

            pozycje[aktualnyGracz] = (pozycje[aktualnyGracz] + rzut) % lista.pola.Length;
            UstawNaPolu(aktualnyGracz);

            Pole pole = lista.pola[pozycje[aktualnyGracz]];
            Debug.Log(gracze[aktualnyGracz].name + " wyrzucil " + kostka1 + " + " + kostka2 + " = " + rzut + " i wszedl na pole: " + pole.name);

            aktualnyGracz = (aktualnyGracz + 1) % gracze.Length;
            Debug.Log("Ruch ma " + gracze[aktualnyGracz].name);
        }
    }

    public Pole PobierzPole(int id)
    {
        return lista.pola[id];
    }

    void UstawNaPolu(int gracz)
    {
        Transform pole = plansza.Find("Pole " + pozycje[gracz]);

        float x = -0.25f;
        float z = 0.25f;
        if (gracz == 1 || gracz == 3) x = 0.25f;
        if (gracz == 2 || gracz == 3) z = -0.25f;

        gracze[gracz].position = pole.position + new Vector3(x, 0.25f, z);
    }
}
