using System.Collections;
using UnityEngine;

public class Dice : MonoBehaviour
{
    public GameObject kostkaPrefab;
    public Transform plansza;
    public float czasLotu = 1.2f;
    public float wysokoscLotu = 2.5f;
    public float wysokoscOdbicia = 0.9f;
    public float dystansOdbicia = 1.0f;
    public float szansaRzadkiej = 0.01f;
    public string nazwaKostki = "Dice";
    public Vector3 przesuniecieRespu = Vector3.zero;

    Vector3 miejsceRespu = new Vector3(8.37f, 2.24f, -1.67f);

    Vector3[] sciany =
    {
        Vector3.zero,
        Vector3.forward,
        Vector3.up,
        Vector3.left,
        Vector3.right,
        Vector3.down,
        Vector3.back
    };

    GameObject kostka;
    bool leci = false;

    bool maPlan = false;
    float czasPlanu;
    Vector3 planRespawn;
    Vector3[] planPunkty;
    float planCzasLotu;
    float[] planCzasyOdbic;
    float planCzasRazem;

    void Awake()
    {
        if (plansza == null)
        {
            plansza = GameObject.Find("Plansza").transform;
        }
    }

    public int LosujOczka()
    {
        return Random.Range(1, 7);
    }

    public bool Leci()
    {
        return leci;
    }

    public void Rzuc(int oczka)
    {
        if (leci)
        {
            return;
        }
        StartCoroutine(Animacja(oczka));
    }

    Vector3 PozycjaPlanu(Vector3 respawn, Vector3[] punkty, float czasLotuPlanu, float[] czasyOdbic, float t)
    {
        if (t < czasLotuPlanu)
        {
            return Vector3.Lerp(respawn, punkty[0], t / czasLotuPlanu);
        }
        t -= czasLotuPlanu;

        for (int i = 0; i < czasyOdbic.Length; i++)
        {
            if (t < czasyOdbic[i])
            {
                return Vector3.Lerp(punkty[i], punkty[i + 1], t / czasyOdbic[i]);
            }
            t -= czasyOdbic[i];
        }
        return punkty[punkty.Length - 1];
    }

    bool TorKolidujeZInnaKostka(Vector3 respawn, Vector3[] punkty, float czasLotuPlanu, float[] czasyOdbic)
    {
        foreach (Dice inna in FindObjectsByType<Dice>())
        {
            if (inna == this || !inna.maPlan)
            {
                continue;
            }

            float przesuniecie = Time.time - inna.czasPlanu;
            if (przesuniecie > inna.planCzasRazem)
            {
                continue;
            }

            for (float t = 0f; t < 6f; t += 0.05f)
            {
                Vector3 moja = PozycjaPlanu(respawn, punkty, czasLotuPlanu, czasyOdbic, t);
                Vector3 jej = PozycjaPlanu(inna.planRespawn, inna.planPunkty, inna.planCzasLotu, inna.planCzasyOdbic, t + przesuniecie);
                moja.y = 0f;
                jej.y = 0f;
                if (Vector3.Distance(moja, jej) < 0.8f)
                {
                    return true;
                }
            }
        }
        return false;
    }

    float ZasiegDoKrawedzi(Vector3 punkt, Vector3 kierunek, float xMin, float xMax, float zMin, float zMax)
    {
        float tx = 1000f;
        float tz = 1000f;

        if (kierunek.x > 0.001f) tx = (xMax - punkt.x) / kierunek.x;
        if (kierunek.x < -0.001f) tx = (xMin - punkt.x) / kierunek.x;
        if (kierunek.z > 0.001f) tz = (zMax - punkt.z) / kierunek.z;
        if (kierunek.z < -0.001f) tz = (zMin - punkt.z) / kierunek.z;

        return Mathf.Min(tx, tz);
    }

    IEnumerator Animacja(int oczka)
    {
        leci = true;

        if (kostka != null)
        {
            Destroy(kostka);
        }
        Vector3 respawn = miejsceRespu + przesuniecieRespu;
        kostka = Instantiate(kostkaPrefab, respawn, Quaternion.identity);
        kostka.name = nazwaKostki;

        Vector3 skala = kostka.transform.localScale;
        float polowaKostki = kostka.GetComponent<MeshFilter>().sharedMesh.bounds.extents.y * skala.y;

        float czasLotuTeraz = czasLotu;
        float wysokosc = wysokoscLotu;
        float obroty = 360f * Random.Range(2, 4);
        int odbicia = Random.Range(1, 4);
        float mnoznikOdbic = 1f;

        bool rzadka = Random.value < szansaRzadkiej;
        if (rzadka)
        {
            kostka.GetComponent<Renderer>().material.color = new Color(1f, 0.8f, 0.2f);
            czasLotuTeraz = czasLotu * 2f;
            wysokosc = wysokoscLotu * 3f;
            obroty = 360f * Random.Range(6, 9);
            odbicia = 3;
            mnoznikOdbic = 1.5f;
            Debug.Log("RZADKA ANIMACJA! (szansa 1%)");
        }

        Bounds srodek = plansza.Find("Srodek").GetComponent<Renderer>().bounds;
        float margines = polowaKostki * 1.5f;
        float xMin = srodek.min.x + margines;
        float xMax = srodek.max.x - margines;
        float zMin = srodek.min.z + margines;
        float zMax = srodek.max.z - margines;
        float y = srodek.max.y + polowaKostki;

        float[] wysokosciOdbic = new float[odbicia];
        float[] dystansy = new float[odbicia];
        float[] czasyOdbic = new float[odbicia];
        float sumaDystansow = 0f;
        float czasRazem = czasLotuTeraz;
        for (int i = 0; i < odbicia; i++)
        {
            wysokosciOdbic[i] = wysokoscOdbicia * mnoznikOdbic / Mathf.Pow(2f, i);
            dystansy[i] = dystansOdbicia * mnoznikOdbic / Mathf.Pow(2f, i);
            czasyOdbic[i] = 0.15f + 0.35f * Mathf.Sqrt(wysokosciOdbic[i]);
            sumaDystansow += dystansy[i];
            czasRazem += czasyOdbic[i];
        }

        Vector3[] punkty = new Vector3[odbicia + 1];
        for (int proba = 0; proba < 80; proba++)
        {
            Vector3 ladowanie = new Vector3(Random.Range(xMin, xMax), y, Random.Range(zMin, zMax));
            Vector3 kierunek = ladowanie - respawn;
            kierunek.y = 0f;
            kierunek.Normalize();

            float zasieg = ZasiegDoKrawedzi(ladowanie, kierunek, xMin, xMax, zMin, zMax);
            float skalaDystansu = Mathf.Min(1f, zasieg / sumaDystansow);

            punkty[0] = ladowanie;
            for (int i = 0; i < odbicia; i++)
            {
                punkty[i + 1] = punkty[i] + kierunek * dystansy[i] * skalaDystansu;
            }

            if (zasieg >= sumaDystansow && !TorKolidujeZInnaKostka(respawn, punkty, czasLotuTeraz, czasyOdbic))
            {
                break;
            }
        }

        planRespawn = respawn;
        planPunkty = punkty;
        planCzasLotu = czasLotuTeraz;
        planCzasyOdbic = czasyOdbic;
        planCzasRazem = czasRazem;
        czasPlanu = Time.time;
        maPlan = true;

        Quaternion koniecObrot = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.up) * Quaternion.FromToRotation(sciany[oczka], Vector3.up);
        Vector3 os = Random.onUnitSphere;

        float czasOgolem = 0f;
        float czas = 0f;
        while (czas < czasLotuTeraz)
        {
            float dt = Time.deltaTime;
            czas += dt;
            czasOgolem += dt;
            float u = Mathf.Clamp01(czas / czasLotuTeraz);

            kostka.transform.position = Vector3.Lerp(respawn, punkty[0], u) + Vector3.up * wysokosc * 4f * u * (1f - u);
            UstawObrot(koniecObrot, os, obroty, czasOgolem / czasRazem);
            if (rzadka)
            {
                kostka.transform.localScale = skala * (1f + 1.2f * Mathf.Sin(Mathf.PI * u));
            }
            yield return null;
        }
        kostka.transform.localScale = skala;

        for (int i = 0; i < odbicia; i++)
        {
            czas = 0f;
            while (czas < czasyOdbic[i])
            {
                float dt = Time.deltaTime;
                czas += dt;
                czasOgolem += dt;
                float u = Mathf.Clamp01(czas / czasyOdbic[i]);

                kostka.transform.position = Vector3.Lerp(punkty[i], punkty[i + 1], u) + Vector3.up * wysokosciOdbic[i] * 4f * u * (1f - u);
                UstawObrot(koniecObrot, os, obroty, czasOgolem / czasRazem);
                yield return null;
            }
        }

        kostka.transform.position = punkty[odbicia];
        kostka.transform.rotation = koniecObrot;
        leci = false;
    }

    void UstawObrot(Quaternion koniecObrot, Vector3 os, float obroty, float postep)
    {
        postep = Mathf.Clamp01(postep);
        float kat = obroty * (1f - postep) * (1f - postep);
        kostka.transform.rotation = Quaternion.AngleAxis(kat, os) * Quaternion.Slerp(Quaternion.identity, koniecObrot, postep);
    }
}
