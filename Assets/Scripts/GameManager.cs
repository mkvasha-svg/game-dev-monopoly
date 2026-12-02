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
    public Dice dice1;
    public Dice dice2;

    ListaPol lista;
    int[] pozycje;
    int aktualnyGracz = 0;

    void Awake()
    {
        GameObject prefabKostki = null;
        foreach (Dice znaleziona in FindObjectsByType<Dice>())
        {
            if (prefabKostki == null)
            {
                prefabKostki = znaleziona.kostkaPrefab;
            }
            if (znaleziona != dice1 && znaleziona != dice2)
            {
                if (dice1 == null) dice1 = znaleziona;
                else if (dice2 == null) dice2 = znaleziona;
            }
        }

        if (dice1 == null) dice1 = StworzKostke(1, prefabKostki);
        if (dice2 == null) dice2 = StworzKostke(2, prefabKostki);

        if (dice1.przesuniecieRespu == Vector3.zero)
        {
            dice1.przesuniecieRespu = new Vector3(0f, 0f, 0.5f);
            dice1.nazwaKostki = "Dice 1";
        }
    }

    Dice StworzKostke(int numer, GameObject prefabKostki)
    {
        GameObject obiekt = new GameObject("Spawner Dice " + numer);
        Dice nowa = obiekt.AddComponent<Dice>();
        nowa.kostkaPrefab = prefabKostki;
        nowa.nazwaKostki = "Dice " + numer;
        nowa.przesuniecieRespu = new Vector3(0f, 0f, numer == 1 ? 0.5f : -0.5f);
        return nowa;
    }

    void Start()
    {
        lista = JsonUtility.FromJson<ListaPol>(plikPol.text);
        pozycje = new int[gracze.Length];

        Debug.Log("Wszyscy gracze stoja na polu: " + lista.pola[0].name);
        Debug.Log("Ruch ma " + gracze[aktualnyGracz].name + " (spacja = rzut kostkami)");
    }

    void Update()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame && !dice1.Leci() && !dice2.Leci())
        {
            int oczka1 = dice1.LosujOczka();
            int oczka2 = dice2.LosujOczka();
            Debug.Log("Wylosowano: " + oczka1 + " i " + oczka2 + " (suma " + (oczka1 + oczka2) + ")");
            dice1.Rzuc(oczka1);
            dice2.Rzuc(oczka2);
        }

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
