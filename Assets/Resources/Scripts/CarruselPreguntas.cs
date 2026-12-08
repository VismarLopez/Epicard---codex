using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class PreguntaCardData
{
    public int id_carta;
    public int id_ejercicio;
    public string nombre_imagen;
    public string palabra_carta;      // Palabra de la carta (ej: "Dance")
    public string texto_pregunta;     // Pregunta en inglés (ej: "What color is the dress?")
    public string respuesta_correcta; // Respuesta correcta (ej: "Red")
    public Carta datosCompletos;      // Objeto Carta para configurar el Prefab
}

public class CarruselPreguntas : MonoBehaviour
{
    [Header("Título de Categoría")]
    public TextMeshProUGUI textoTituloCategoria;

    [Header("Progreso de Preguntas en Juego")]
    public BarraProgresoUI barraProgresoPreguntas;

    [Header("Prefab y Ranuras del Carrusel")]
    public GameObject prefabCartaUnica;       // Tu Prefab con CartaUICompleta
    public RectTransform slotIzq;
    public RectTransform slotCentro;
    public RectTransform slotDer;

    [Header("UI Sección Pregunta (Fase 1)")]
    public RectTransform panelPreguntaContenedor;
    public TextMeshProUGUI textoPreguntaUI;   // Muestra la pregunta (ej: "What color is the dress?")
    public TMP_InputField inputRespuesta;     // Campo para escribir la respuesta
    public Button botonValidarRespuesta;      // Botón "Responder"
    public Image imagenMarcoInput;
    public Color colorMarcoNormal = Color.white;
    public Color colorMarcoCorrecto = Color.green;
    public Color colorMarcoIncorrecto = Color.red;

    [Header("Mini Paneles de Feedback (Correcto / Incorrecto)")]
    public GameObject miniPanelCorrecto;
    public Button botonSiguienteCorrecto;

    public GameObject miniPanelIncorrecto;
    public Button botonSeguirIntentando;

    [Header("Efecto Confeti")]
    public Image imagenConfetti;
    public Sprite[] framesConfetti;
    public float fpsConfetti = 24f;

    [Header("Duración de Animaciones")]
    public float duracionAnimacion = 0.4f;
    public float duracionDeslizamientoUI = 0.6f;

    private List<PreguntaCardData> listaPreguntas = new List<PreguntaCardData>();
    private int indiceActual = 0;
    private bool enAnimacion = false;
    private bool esperandoConfirmacionPanel = false;
    private string categoriaActual = "verbos";
    private string dificultadActual = "BASICO";

    // Instancias activas del Prefab en cada slot
    private CartaUICompleta instanciaIzq;
    private CartaUICompleta instanciaCentro;
    private CartaUICompleta instanciaDer;

    // Posiciones Cartas y UI
    private Vector2 posIzq, posCentro, posDer, posFueraIzq, posFueraDer;
    private Vector2 tamanoCentro, tamanoPequeno;
    private Vector2 posPreguntaCentro, posPreguntaFueraIzq, posPreguntaFueraDer;

    void Awake()
    {
        GuardarTransformacionesIniciales();
        InstanciarPrefabsEnSlots();
    }

    void Start()
    {
        if (imagenConfetti != null) imagenConfetti.gameObject.SetActive(false);
        OcultarMiniPanelesFeedback();

        if (inputRespuesta != null)
        {
            inputRespuesta.onSubmit.AddListener(OnInputSubmitted);
        }

        if (botonValidarRespuesta != null)
            botonValidarRespuesta.onClick.AddListener(ValidarRespuestaEscrita);

        if (botonSiguienteCorrecto != null)
            botonSiguienteCorrecto.onClick.AddListener(OnClickSiguienteCorrecto);

        if (botonSeguirIntentando != null)
            botonSeguirIntentando.onClick.AddListener(OnClickSeguirIntentando);
    }

    void OnDestroy()
    {
        if (inputRespuesta != null)
        {
            inputRespuesta.onSubmit.RemoveListener(OnInputSubmitted);
        }

        if (botonValidarRespuesta != null)
            botonValidarRespuesta.onClick.RemoveListener(ValidarRespuestaEscrita);

        if (botonSiguienteCorrecto != null)
            botonSiguienteCorrecto.onClick.RemoveListener(OnClickSiguienteCorrecto);

        if (botonSeguirIntentando != null)
            botonSeguirIntentando.onClick.RemoveListener(OnClickSeguirIntentando);
    }

    void GuardarTransformacionesIniciales()
    {
        posCentro = slotCentro.anchoredPosition;
        posIzq = slotIzq.anchoredPosition;
        posDer = slotDer.anchoredPosition;

        float distanciaXIzq = posCentro.x - posIzq.x;
        posFueraIzq = new Vector2(posIzq.x - distanciaXIzq, posIzq.y);

        float distanciaXDer = posDer.x - posCentro.x;
        posFueraDer = new Vector2(posDer.x + distanciaXDer, posDer.y);

        tamanoCentro = slotCentro.sizeDelta;
        tamanoPequeno = slotDer.sizeDelta;

        // Panel de Preguntas UI
        if (panelPreguntaContenedor != null)
        {
            posPreguntaCentro = panelPreguntaContenedor.anchoredPosition;
            posPreguntaFueraIzq = new Vector2(posPreguntaCentro.x - 1200f, posPreguntaCentro.y);
            posPreguntaFueraDer = new Vector2(posPreguntaCentro.x + 1200f, posPreguntaCentro.y);
        }
    }

    void InstanciarPrefabsEnSlots()
    {
        if (prefabCartaUnica == null) return;

        instanciaIzq = CrearCartaEnSlot(slotIzq);
        instanciaCentro = CrearCartaEnSlot(slotCentro);
        instanciaDer = CrearCartaEnSlot(slotDer);
    }

    private CartaUICompleta CrearCartaEnSlot(RectTransform slot)
    {
        if (slot == null) return null;

        foreach (Transform child in slot) Destroy(child.gameObject);

        GameObject obj = Instantiate(prefabCartaUnica, slot);
        RectTransform rt = obj.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }

        return obj.GetComponent<CartaUICompleta>();
    }

    public bool IniciarCategoriaPreguntas(string nombreCategoria, string dificultadSeleccionada)
    {
        categoriaActual = nombreCategoria.ToLower();
        dificultadActual = dificultadSeleccionada.ToUpper();

        CargarPreguntasDesdeBaseDeDatos(categoriaActual, dificultadActual);

        if (listaPreguntas != null && listaPreguntas.Count > 0)
        {
            indiceActual = 0;
            enAnimacion = false;
            esperandoConfirmacionPanel = false;

            if (textoTituloCategoria != null)
            {
                textoTituloCategoria.text = "The Questions!";
            }

            ResetearPanelesUI(instantaneo: true);
            ActualizarVista();
            ActualizarBarraProgresoPreguntas();
            return true;
        }

        Debug.LogWarning("No hay ejercicios tipo PREGUNTA pendientes para: " + nombreCategoria + " en nivel " + dificultadActual);
        return false;
    }

    private void ActualizarBarraProgresoPreguntas()
    {
        if (barraProgresoPreguntas == null) return;
        if (GameDatabaseManager.Instance == null || GameDatabaseManager.Instance.Connection == null) return;

        int idUsuarioActual = PlayerPrefs.GetInt("UltimoUsuarioID", 1);

        var (completados, total) = GameDatabaseManager.Instance.ObtenerProgreso(
            idUsuarioActual,
            "PREGUNTA",
            dificultadActual,
            null
        );

        barraProgresoPreguntas.ActualizarProgreso(completados, total);
    }

    void CargarPreguntasDesdeBaseDeDatos(string nombreCategoria, string dificultad)
    {
        listaPreguntas.Clear();

        if (GameDatabaseManager.Instance == null || GameDatabaseManager.Instance.Connection == null)
        {
            Debug.LogError("Error: La base de datos no está inicializada.");
            return;
        }

        var conexion = GameDatabaseManager.Instance.Connection;
        int idUsuarioActual = PlayerPrefs.GetInt("UltimoUsuarioID", -1);
        if (idUsuarioActual == -1)
        {
            Debug.LogError("Error: No se encontró un ID de usuario activo en PlayerPrefs.");
            return;
        }

        // Ya no filtra por categoría: trae todos los ejercicios PREGUNTA pendientes de la dificultad elegida
        string query = @"
        SELECT DISTINCT c.id_carta, e.id_ejercicio, c.palabra, c.subtitulo, c.significado, e.pregunta, e.respuesta_correcta
        FROM ejercicios e
        LEFT JOIN cartas_pregunta cp ON e.id_ejercicio = cp.id_ejercicio
        LEFT JOIN cartas c ON cp.id_carta = c.id_carta
        LEFT JOIN progreso_ejercicios p ON e.id_ejercicio = p.id_ejercicio AND p.id_usuario = ?
        WHERE UPPER(TRIM(e.dificultad)) = UPPER(TRIM(?))
          AND UPPER(TRIM(e.tipo_ejercicio)) = 'PREGUNTA'
          AND (p.completado IS NULL OR p.completado = 0)
        ORDER BY e.id_ejercicio ASC";

        var preguntasDB = conexion.Query<PreguntaDTO>(query, idUsuarioActual, dificultad);

        foreach (var item in preguntasDB)
        {
            string palabraSegura = !string.IsNullOrWhiteSpace(item.palabra) ? item.palabra : "Default";

            Carta cartaModel = new Carta
            {
                id_carta = item.id_carta,
                palabra = item.palabra ?? "",
                subtitulo = item.subtitulo ?? "",
                significado = item.significado ?? ""
            };

            listaPreguntas.Add(new PreguntaCardData
            {
                id_carta = item.id_carta,
                id_ejercicio = item.id_ejercicio,
                nombre_imagen = palabraSegura.ToLower(),
                palabra_carta = palabraSegura,
                texto_pregunta = item.pregunta,
                respuesta_correcta = item.respuesta_correcta,
                datosCompletos = cartaModel
            });
        }

        Debug.Log($"Se cargaron {listaPreguntas.Count} preguntas pendientes en Nivel {dificultad.ToUpper()}");
    }

    private class PreguntaDTO
    {
        public int id_carta { get; set; }
        public int id_ejercicio { get; set; }
        public string palabra { get; set; }
        public string subtitulo { get; set; }
        public string significado { get; set; }
        public string pregunta { get; set; }
        public string respuesta_correcta { get; set; }
    }

    private void OnInputSubmitted(string texto)
    {
        if (!enAnimacion && !esperandoConfirmacionPanel)
        {
            ValidarRespuestaEscrita();
        }
    }

    void ActualizarVista()
    {
        if (listaPreguntas == null || listaPreguntas.Count == 0) return;

        // Configurar Carta Central
        slotCentro.gameObject.SetActive(true);
        ConfigurarSlot(instanciaCentro, listaPreguntas[indiceActual]);

        // Configurar Carta Izquierda
        if (indiceActual > 0)
        {
            slotIzq.gameObject.SetActive(true);
            ConfigurarSlot(instanciaIzq, listaPreguntas[indiceActual - 1]);
        }
        else
        {
            slotIzq.gameObject.SetActive(false);
        }

        // Configurar Carta Derecha
        if (indiceActual < listaPreguntas.Count - 1)
        {
            slotDer.gameObject.SetActive(true);
            ConfigurarSlot(instanciaDer, listaPreguntas[indiceActual + 1]);
        }
        else
        {
            slotDer.gameObject.SetActive(false);
        }

        slotCentro.SetAsLastSibling();

        // Actualizar el texto de la pregunta en la UI
        if (textoPreguntaUI != null)
        {
            textoPreguntaUI.text = listaPreguntas[indiceActual].texto_pregunta;
        }

        if (inputRespuesta != null)
        {
            inputRespuesta.text = "";
            inputRespuesta.interactable = true;
        }

        SetColorMarco(colorMarcoNormal);
        StartCoroutine(ReactivarFocusInput());
    }

    private void ConfigurarSlot(CartaUICompleta componenteCarta, PreguntaCardData data)
    {
        if (componenteCarta == null || data == null) return;

        Sprite spriteCarta = Resources.Load<Sprite>("CartasCanva/" + data.palabra_carta);
        if (spriteCarta == null)
        {
            spriteCarta = Resources.Load<Sprite>("img/" + categoriaActual + "/" + data.nombre_imagen);
        }
        if (spriteCarta == null)
        {
            spriteCarta = Resources.Load<Sprite>("CartasCanva/Default");
        }

        componenteCarta.ConfigurarCartaCompleta(data.datosCompletos, spriteCarta);
    }

    IEnumerator ReactivarFocusInput()
    {
        yield return null;
        if (inputRespuesta != null && inputRespuesta.interactable && !esperandoConfirmacionPanel)
        {
            inputRespuesta.ActivateInputField();
        }
    }

    public void ValidarRespuestaEscrita()
    {
        if (enAnimacion || esperandoConfirmacionPanel) return;

        string respuestaUsuario = inputRespuesta.text.Trim().ToLower();
        string respuestaCorrecta = listaPreguntas[indiceActual].respuesta_correcta.Trim().ToLower();

        if (respuestaUsuario == respuestaCorrecta)
        {
            SetColorMarco(colorMarcoCorrecto);
            StartCoroutine(FlujoRespuestaCorrecta());
        }
        else
        {
            SetColorMarco(colorMarcoIncorrecto);
            enAnimacion = true;
            MostrarMiniPanelIncorrecto();
        }
    }

    private void MostrarMiniPanelCorrecto()
    {
        esperandoConfirmacionPanel = true;
        GestorAudioJuego.Instance?.ReproducirCorrecto();
        if (miniPanelIncorrecto != null) miniPanelIncorrecto.SetActive(false);
        if (miniPanelCorrecto != null)
        {
            miniPanelCorrecto.transform.SetAsLastSibling();
            miniPanelCorrecto.SetActive(true);
        }
    }

    private void MostrarMiniPanelIncorrecto()
    {
        esperandoConfirmacionPanel = true;
        GestorAudioJuego.Instance?.ReproducirIncorrecto();
        if (inputRespuesta != null)
        {
            inputRespuesta.DeactivateInputField();
            inputRespuesta.interactable = false;
        }

        if (miniPanelCorrecto != null) miniPanelCorrecto.SetActive(false);
        if (miniPanelIncorrecto != null)
        {
            miniPanelIncorrecto.transform.SetAsLastSibling();
            miniPanelIncorrecto.SetActive(true);
        }
    }

    private void OcultarMiniPanelesFeedback()
    {
        esperandoConfirmacionPanel = false;
        if (miniPanelCorrecto != null) miniPanelCorrecto.SetActive(false);
        if (miniPanelIncorrecto != null) miniPanelIncorrecto.SetActive(false);
    }

    public void OnClickSiguienteCorrecto()
    {
        if (!esperandoConfirmacionPanel) return;

        OcultarMiniPanelesFeedback();
        StartCoroutine(AvanzarTrasConfirmarCorrecto());
    }

    public void OnClickSeguirIntentando()
    {
        OcultarMiniPanelesFeedback();
        enAnimacion = false;

        if (inputRespuesta != null)
        {
            inputRespuesta.text = "";
            inputRespuesta.interactable = true;
        }

        SetColorMarco(colorMarcoNormal);
        StartCoroutine(ReactivarFocusInput());
    }

    IEnumerator FlujoRespuestaCorrecta()
    {
        enAnimacion = true;
        SetColorMarco(colorMarcoCorrecto);
        yield return new WaitForSeconds(0.3f);

        if (inputRespuesta != null)
        {
            inputRespuesta.DeactivateInputField();
            inputRespuesta.interactable = false;
        }

        // Registrar progreso en Base de Datos
        int idUsuarioActual = PlayerPrefs.GetInt("UltimoUsuarioID", 1);
        int idEjercicioCompletado = listaPreguntas[indiceActual].id_ejercicio;

        if (GameDatabaseManager.Instance != null)
        {
            GameDatabaseManager.Instance.RegistrarProgreso(idUsuarioActual, idEjercicioCompletado, true);
            ActualizarBarraProgresoPreguntas();
            Debug.Log($"Progreso registrado en BD para Pregunta Ejercicio ID: {idEjercicioCompletado}");
        }

        yield return StartCoroutine(ReproducirConfetti());

        MostrarMiniPanelCorrecto();
    }

    private IEnumerator AvanzarTrasConfirmarCorrecto()
    {
        if (indiceActual < listaPreguntas.Count - 1)
        {
            yield return StartCoroutine(MoverCarruselSiguiente());
        }
        else
        {
            Debug.Log("¡Todas las preguntas completadas!");
            MenuJuego menu = FindObjectOfType<MenuJuego>();
            if (menu != null) menu.MostrarMenuPrincipal();
        }

        if (inputRespuesta != null) inputRespuesta.interactable = true;
        enAnimacion = false;
    }

    private void SetColorMarco(Color color)
    {
        if (imagenMarcoInput != null)
        {
            imagenMarcoInput.color = color;
        }
    }

    void ResetearPanelesUI(bool instantaneo = false)
    {
        if (instantaneo)
        {
            OcultarMiniPanelesFeedback();

            if (panelPreguntaContenedor != null)
                panelPreguntaContenedor.anchoredPosition = posPreguntaCentro;

            if (inputRespuesta != null)
            {
                inputRespuesta.text = "";
                inputRespuesta.interactable = true;
            }

            SetColorMarco(colorMarcoNormal);
        }
    }

    IEnumerator ReproducirConfetti()
    {
        if (imagenConfetti != null && framesConfetti != null && framesConfetti.Length > 0)
        {
            imagenConfetti.gameObject.SetActive(true);
            WaitForSeconds esperaFrame = new WaitForSeconds(1f / fpsConfetti);

            for (int i = 0; i < framesConfetti.Length; i++)
            {
                imagenConfetti.sprite = framesConfetti[i];
                yield return esperaFrame;
            }

            imagenConfetti.gameObject.SetActive(false);
        }
    }

    IEnumerator MoverCarruselSiguiente()
    {
        float tiempo = 0f;
        slotDer.SetAsLastSibling();

        while (tiempo < duracionAnimacion)
        {
            tiempo += Time.deltaTime;
            float tRelativo = Mathf.Clamp01(tiempo / duracionAnimacion);
            float t = tRelativo * tRelativo * (3f - 2f * tRelativo);

            slotCentro.anchoredPosition = Vector2.Lerp(posCentro, posIzq, t);
            slotCentro.sizeDelta = Vector2.Lerp(tamanoCentro, tamanoPequeno, t);

            slotDer.anchoredPosition = Vector2.Lerp(posDer, posCentro, t);
            slotDer.sizeDelta = Vector2.Lerp(tamanoPequeno, tamanoCentro, t);

            if (slotIzq.gameObject.activeSelf)
            {
                slotIzq.anchoredPosition = Vector2.Lerp(posIzq, posFueraIzq, t);
            }

            yield return null;
        }

        indiceActual++;
        ResetearTransformaciones();
        ActualizarVista();
    }

    void ResetearTransformaciones()
    {
        slotCentro.anchoredPosition = posCentro;
        slotCentro.sizeDelta = tamanoCentro;

        slotDer.anchoredPosition = posDer;
        slotDer.sizeDelta = tamanoPequeno;

        slotIzq.anchoredPosition = posIzq;
        slotIzq.sizeDelta = tamanoPequeno;
    }
}