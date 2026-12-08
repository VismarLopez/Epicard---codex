using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class MusicaInfo
{
    public string dificultad;
    public string genero;
    public string titulo;
    public string spriteCover;
    public string rutaAudio;
    public string rutaInstrumental; // Opcional (si está vacío, JuegoCancionItem busca rutaAudio + "_instrumental")
    public string letraTiempos;
    public bool completada;
}

public class CarruselMusica : MonoBehaviour
{
    [Header("Slots del Carrusel")]
    public RectTransform slotIzq;
    public RectTransform slotCentro;
    public RectTransform slotDer;
    public GameObject prefabItemCancion;

    private List<MusicaInfo> listaCanciones = new List<MusicaInfo>();
    private int indiceActual = 0;
    private bool enAnimacion = false;
    public float duracionAnimacion = 0.4f;

    private GameObject instanciaCentro;
    private GameObject instanciaIzq;
    private GameObject instanciaDer;

    private Vector2 posIzq, posCentro, posDer, posFueraIzq, posFueraDer;
    private Vector2 tamanoCentro, tamanoPequeno;

    void Awake()
    {
        ConfigurarPosiciones();
    }

    void ConfigurarPosiciones()
    {
        if (slotCentro == null) return;
        posCentro = slotCentro.anchoredPosition;
        posIzq = slotIzq.anchoredPosition;
        posDer = slotDer.anchoredPosition;

        posFueraIzq = new Vector2(posIzq.x - (posCentro.x - posIzq.x), posIzq.y);
        posFueraDer = new Vector2(posDer.x + (posDer.x - posCentro.x), posDer.y);

        tamanoCentro = slotCentro.sizeDelta;
        tamanoPequeno = slotDer.sizeDelta;
    }

    public bool IniciarMusicaPorDificultad(string dificultadSeleccionada)
    {
        DetenerItemsActivos();
        listaCanciones.Clear();

        TextAsset txt = Resources.Load<TextAsset>("canciones");
        if (txt == null)
        {
            Debug.LogError("No se encontró canciones.txt en Resources.");
            return false;
        }

        string[] lineas = txt.text.Split(new char[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);

        foreach (string linea in lineas)
        {
            string l = linea.Trim();
            if (string.IsNullOrEmpty(l) || l.StartsWith("#")) continue;

            string[] partes = l.Split(new char[] { ',' }, 6);
            if (partes.Length >= 6)
            {
                string dif = partes[0].Trim().ToUpper();
                if (dif == dificultadSeleccionada.ToUpper())
                {
                    string genero = partes[1].Trim();
                    string titulo = partes[2].Trim();
                    string sprite = partes[3].Trim();
                    string audio = partes[4].Trim();
                    string letra = partes[5].Trim();

                    bool completada = PlayerPrefs.GetInt($"Musica_{dif}_{genero}_{titulo}_Completada", 0) == 1;

                    listaCanciones.Add(new MusicaInfo
                    {
                        dificultad = dif,
                        genero = genero,
                        titulo = titulo,
                        spriteCover = sprite,
                        rutaAudio = audio,
                        rutaInstrumental = audio + "_instrumental",
                        letraTiempos = letra,
                        completada = completada
                    });
                }
            }
        }

        if (listaCanciones.Count > 0)
        {
            indiceActual = 0;
            InstanciarSlotsIniciales();
            ActualizarVistaCarrusel();
            return true;
        }
        return false;
    }

    void InstanciarSlotsIniciales()
    {
        instanciaCentro = CrearInstancia(slotCentro);
        instanciaIzq = CrearInstancia(slotIzq);
        instanciaDer = CrearInstancia(slotDer);
    }

    GameObject CrearInstancia(RectTransform slot)
    {
        foreach (Transform child in slot) Destroy(child.gameObject);
        GameObject obj = Instantiate(prefabItemCancion, slot);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        return obj;
    }

    void ActualizarVistaCarrusel()
    {
        if (listaCanciones.Count == 0) return;

        slotCentro.gameObject.SetActive(true);
        AsignarDatos(instanciaCentro, listaCanciones[indiceActual]);

        if (indiceActual > 0)
        {
            slotIzq.gameObject.SetActive(true);
            AsignarDatos(instanciaIzq, listaCanciones[indiceActual - 1]);
        }
        else slotIzq.gameObject.SetActive(false);

        if (indiceActual < listaCanciones.Count - 1)
        {
            slotDer.gameObject.SetActive(true);
            AsignarDatos(instanciaDer, listaCanciones[indiceActual + 1]);
        }
        else slotDer.gameObject.SetActive(false);

        slotCentro.SetAsLastSibling();
    }

    void AsignarDatos(GameObject obj, MusicaInfo info)
    {
        if (obj == null) return;
        JuegoCancionItem item = obj.GetComponent<JuegoCancionItem>();
        if (item != null)
        {
            item.ConfigurarCancion(
                info.dificultad,
                info.genero,
                info.titulo,
                info.spriteCover,
                info.rutaAudio,
                info.letraTiempos,
                info.rutaInstrumental
            );
        }
    }

    public void SiguienteCancion()
    {
        if (enAnimacion || indiceActual >= listaCanciones.Count - 1) return;
        DetenerItemsActivos();
        StartCoroutine(AnimarDesplazamiento(true));
        
    }

    public void AnteriorCancion()
    {
        if (enAnimacion || indiceActual <= 0) return;
        DetenerItemsActivos();
        StartCoroutine(AnimarDesplazamiento(false));
    }

    IEnumerator AnimarDesplazamiento(bool siguiente)
    {
        enAnimacion = true;
        float t = 0f;

        RectTransform saliente = slotCentro;
        RectTransform entrante = siguiente ? slotDer : slotIzq;
        entrante.SetAsLastSibling();

        while (t < duracionAnimacion)
        {
            t += Time.deltaTime;
            float progreso = Mathf.Clamp01(t / duracionAnimacion);
            float curva = progreso * progreso * (3f - 2f * progreso);

            saliente.anchoredPosition = Vector2.Lerp(posCentro, siguiente ? posIzq : posDer, curva);
            entrante.anchoredPosition = Vector2.Lerp(siguiente ? posDer : posIzq, posCentro, curva);

            yield return null;
        }

        indiceActual += siguiente ? 1 : -1;
        ResetearTransformacionesSlots();
        ActualizarVistaCarrusel();
        enAnimacion = false;
    }

    void ResetearTransformacionesSlots()
    {
        slotCentro.anchoredPosition = posCentro;
        slotCentro.sizeDelta = tamanoCentro;
        slotIzq.anchoredPosition = posIzq;
        slotIzq.sizeDelta = tamanoPequeno;
        slotDer.anchoredPosition = posDer;
        slotDer.sizeDelta = tamanoPequeno;
    }

    public void DetenerItemsActivos()
    {
        GameObject[] slots = { instanciaCentro, instanciaIzq, instanciaDer };
        foreach (var go in slots)
        {
            if (go == null) continue;
            var item = go.GetComponent<JuegoCancionItem>();
            if (item != null) item.Detener();
        }
    }

    public void DetenerCarruselMusica()
    {
        enAnimacion = false;
        DetenerItemsActivos();
    }
}