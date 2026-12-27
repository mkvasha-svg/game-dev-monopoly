using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Dice : MonoBehaviour
{
    struct Pudelko
    {
        public Vector3 srodek;
        public Quaternion obrot;
        public Vector3 polowy;
        public float gora;
    }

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
    List<Vector3> planPunkty = new List<Vector3>();
    float planCzasLotu;
    List<float> planCzasyOdbic = new List<float>();
    float planCzasRazem;

    List<Pudelko> przeszkody = new List<Pudelko>();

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

    Vector3 PozycjaPlanu(Vector3 respawn, List<Vector3> punkty, float czasLotuPlanu, List<float> czasyOdbic, float t)
    {
        if (t < czasLotuPlanu)
        {
            return Vector3.Lerp(respawn, punkty[0], t / czasLotuPlanu);
        }
        t -= czasLotuPlanu;

        for (int i = 0; i < czasyOdbic.Count; i++)
        {
            if (t < czasyOdbic[i])
            {
                return Vector3.Lerp(punkty[i], punkty[i + 1], t / czasyOdbic[i]);
            }
            t -= czasyOdbic[i];
        }
        return punkty[punkty.Count - 1];
    }

    bool TorKolidujeZInnaKostka(Vector3 respawn, List<Vector3> punkty, float czasLotuPlanu, List<float> czasyOdbic)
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

    void PobierzPrzeszkody(float margines)
    {
        przeszkody.Clear();
        foreach (PrzeszkodaKostek przeszkoda in FindObjectsByType<PrzeszkodaKostek>())
        {
            BoxCollider pudelko = przeszkoda.GetComponent<BoxCollider>();
            Transform t = pudelko.transform;
            Vector3 polowy = Vector3.Scale(pudelko.size, t.lossyScale) * 0.5f;

            Pudelko nowe = new Pudelko();
            nowe.srodek = t.TransformPoint(pudelko.center);
            nowe.obrot = t.rotation;
            nowe.polowy = new Vector3(polowy.x + margines, polowy.y, polowy.z + margines);
            nowe.gora = pudelko.bounds.max.y;
            przeszkody.Add(nowe);
        }
    }

    bool WPodstawiePrzeszkody(Vector3 punkt, float dolKostki)
    {
        foreach (Pudelko p in przeszkody)
        {
            Vector3 lokalny = Quaternion.Inverse(p.obrot) * (punkt - p.srodek);
            if (Mathf.Abs(lokalny.x) < p.polowy.x && Mathf.Abs(lokalny.z) < p.polowy.z && dolKostki < p.gora)
            {
                return true;
            }
        }
        return false;
    }

    bool LotKolidujeZPrzeszkoda(Vector3 respawn, Vector3 ladowanie, float wysokosc, float polowaKostki)
    {
        for (int k = 0; k <= 20; k++)
        {
            float u = k / 20f;
            Vector3 punkt = Vector3.Lerp(respawn, ladowanie, u) + Vector3.up * wysokosc * 4f * u * (1f - u);
            if (WPodstawiePrzeszkody(punkt, punkt.y - polowaKostki))
            {
                return true;
            }
        }
        return false;
    }

    bool UderzeniePrzeszkody(Vector3 a, Vector3 b, float wysokoscLuku, float poziomZiemi, float polowaKostki, out float s, out Vector3 normalna)
    {
        s = 0f;
        normalna = Vector3.zero;
        float najblizsze = 2f;

        foreach (Pudelko p in przeszkody)
        {
            Quaternion odwrotny = Quaternion.Inverse(p.obrot);
            Vector3 la = odwrotny * (a - p.srodek);
            Vector3 d = odwrotny * (b - p.srodek) - la;

            float wejscie = 0f;
            float wyjscie = 1f;
            Vector3 lokalna = Vector3.zero;
            bool trafia = true;

            for (int os = 0; os < 2; os++)
            {
                float poczatek = os == 0 ? la.x : la.z;
                float przesuniecie = os == 0 ? d.x : d.z;
                float polowa = os == 0 ? p.polowy.x : p.polowy.z;

                if (Mathf.Abs(przesuniecie) < 0.00001f)
                {
                    if (Mathf.Abs(poczatek) >= polowa)
                    {
                        trafia = false;
                        break;
                    }
                    continue;
                }

                float t1 = (-polowa - poczatek) / przesuniecie;
                float t2 = (polowa - poczatek) / przesuniecie;
                float tMin = Mathf.Min(t1, t2);
                float tMax = Mathf.Max(t1, t2);

                if (tMin > wejscie)
                {
                    wejscie = tMin;
                    float znak = -Mathf.Sign(przesuniecie);
                    lokalna = os == 0 ? new Vector3(znak, 0f, 0f) : new Vector3(0f, 0f, znak);
                }
                if (tMax < wyjscie)
                {
                    wyjscie = tMax;
                }
                if (wejscie > wyjscie)
                {
                    trafia = false;
                    break;
                }
            }

            if (!trafia || wejscie <= 0.0001f || wejscie >= 1f || lokalna == Vector3.zero)
            {
                continue;
            }

            float wyjscieNaOdcinku = Mathf.Min(wyjscie, 1f);
            float wysokoscPrzyWejsciu = 4f * wysokoscLuku * wejscie * (1f - wejscie);
            float wysokoscPrzyWyjsciu = 4f * wysokoscLuku * wyjscieNaOdcinku * (1f - wyjscieNaOdcinku);
            float potrzebna = p.gora - poziomZiemi + polowaKostki;
            if (wysokoscPrzyWejsciu >= potrzebna && wysokoscPrzyWyjsciu >= potrzebna)
            {
                continue;
            }

            if (wejscie < najblizsze)
            {
                najblizsze = wejscie;
                normalna = p.obrot * lokalna;
            }
        }

        if (najblizsze > 1f)
        {
            return false;
        }
        s = najblizsze;
        return true;
    }

    void PlanujOdbicia(Vector3 ladowanie, Vector3 kierunek, float skalaDystansu, float[] dystansy, float[] wysokosci, float[] czasy,
        float polowaKostki, float xMin, float xMax, float zMin, float zMax,
        List<Vector3> punkty, List<float> wysokosciLukow, List<float> czasyLukow)
    {
        punkty.Clear();
        wysokosciLukow.Clear();
        czasyLukow.Clear();
        punkty.Add(ladowanie);

        for (int i = 0; i < dystansy.Length; i++)
        {
            float dystans = dystansy[i] * skalaDystansu;
            float wysokosc = wysokosci[i];
            float czas = czasy[i];
            Vector3 start = punkty[punkty.Count - 1];

            for (int proba = 0; proba < 4; proba++)
            {
                Vector3 koniec = start + kierunek * dystans;
                float s;
                Vector3 normalna;

                if (proba < 3 && UderzeniePrzeszkody(start, koniec, wysokosc, ladowanie.y, polowaKostki, out s, out normalna))
                {
                    Vector3 punktUderzenia = Vector3.Lerp(start, koniec, s);
                    punkty.Add(punktUderzenia);
                    wysokosciLukow.Add(wysokosc * s);
                    czasyLukow.Add(Mathf.Max(0.05f, czas * s));

                    kierunek = Vector3.Reflect(kierunek, normalna);
                    kierunek.y = 0f;
                    kierunek.Normalize();

                    float zostalo = 1f - s;
                    dystans *= zostalo * 0.8f;
                    wysokosc *= zostalo * 0.8f;
                    czas = Mathf.Max(0.12f, czas * zostalo);
                    start = punktUderzenia;
                    continue;
                }

                koniec.x = Mathf.Clamp(koniec.x, xMin, xMax);
                koniec.z = Mathf.Clamp(koniec.z, zMin, zMax);
                punkty.Add(koniec);
                wysokosciLukow.Add(wysokosc);
                czasyLukow.Add(czas);
                break;
            }
        }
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

        PobierzPrzeszkody(polowaKostki * 1.2f);

        float[] wysokosciOdbic = new float[odbicia];
        float[] dystansy = new float[odbicia];
        float[] czasyBazowe = new float[odbicia];
        float sumaDystansow = 0f;
        for (int i = 0; i < odbicia; i++)
        {
            wysokosciOdbic[i] = wysokoscOdbicia * mnoznikOdbic / Mathf.Pow(2f, i);
            dystansy[i] = dystansOdbicia * mnoznikOdbic / Mathf.Pow(2f, i);
            czasyBazowe[i] = 0.15f + 0.35f * Mathf.Sqrt(wysokosciOdbic[i]);
            sumaDystansow += dystansy[i];
        }

        List<Vector3> punkty = new List<Vector3>();
        List<float> wysokosciLukow = new List<float>();
        List<float> czasyOdbic = new List<float>();
        for (int proba = 0; proba < 80; proba++)
        {
            Vector3 ladowanie = new Vector3(Random.Range(xMin, xMax), y, Random.Range(zMin, zMax));
            if (LotKolidujeZPrzeszkoda(respawn, ladowanie, wysokosc, polowaKostki))
            {
                continue;
            }

            Vector3 kierunek = ladowanie - respawn;
            kierunek.y = 0f;
            kierunek.Normalize();

            float zasieg = ZasiegDoKrawedzi(ladowanie, kierunek, xMin, xMax, zMin, zMax);
            float skalaDystansu = Mathf.Min(1f, zasieg / sumaDystansow);

            PlanujOdbicia(ladowanie, kierunek, skalaDystansu, dystansy, wysokosciOdbic, czasyBazowe,
                polowaKostki, xMin, xMax, zMin, zMax, punkty, wysokosciLukow, czasyOdbic);

            if (zasieg >= sumaDystansow && !TorKolidujeZInnaKostka(respawn, punkty, czasLotuTeraz, czasyOdbic))
            {
                break;
            }
        }

        float czasRazem = czasLotuTeraz;
        for (int i = 0; i < czasyOdbic.Count; i++)
        {
            czasRazem += czasyOdbic[i];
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

        for (int i = 0; i < czasyOdbic.Count; i++)
        {
            czas = 0f;
            while (czas < czasyOdbic[i])
            {
                float dt = Time.deltaTime;
                czas += dt;
                czasOgolem += dt;
                float u = Mathf.Clamp01(czas / czasyOdbic[i]);

                kostka.transform.position = Vector3.Lerp(punkty[i], punkty[i + 1], u) + Vector3.up * wysokosciLukow[i] * 4f * u * (1f - u);
                UstawObrot(koniecObrot, os, obroty, czasOgolem / czasRazem);
                yield return null;
            }
        }

        kostka.transform.position = punkty[punkty.Count - 1];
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
