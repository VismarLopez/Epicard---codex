using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Windows.Speech;
using TMPro;
using System.Linq;

[System.Serializable]
public class TarjetaData
{
    public int id_carta;
    public int id_ejercicio;
    public string nombre_imagen;
    public string palabra_correcta;
    public Carta datosCompletos; // Guarda el objeto Carta completo para configurar el Prefab
}


public class CarruselJuego : MonoBehaviour
{
    [Header("Título de Categoría")]
    public TextMeshProUGUI textoTituloCategoria;

    [Header("Prefab y Ranuras del Carrusel")]
    public GameObject prefabCartaUnica;       // Tu Prefab con CartaUICompleta
    public RectTransform slotIzq;             // Contenedor vacío con posición/tamaño de carta izquierda
    public RectTransform slotCentro;          // Contenedor vacío con posición/tamaño de carta central
    public RectTransform slotDer;             // Contenedor vacío con posición/tamaño de carta derecha

    [Header("UI Entrada (Fase 1: Escritura)")]
    public RectTransform panelInputContenedor;
    public TMP_InputField inputPalabra;
    public TextMeshProUGUI textoPantalla;
    public Button botonValidarEscritura;
    public Image imagenMarcoInput;
    public Color colorMarcoNormal = Color.white;
    public Color colorMarcoCorrecto = Color.green;
    public Color colorMarcoIncorrecto = Color.red;

    [Header("UI Pronunciación (Fase 2: Audio/Grabación)")]
    public RectTransform panelPronunciacionContenedor;
    public Button botonPlayAudio;
    public Button botonGrabarVoz;
    public Button botonSaltarPronunciacion;
    public Image imagenBotonGrabar;
    public Sprite spriteMicrofonoApagado;
    public Sprite spriteMicrofonoEncendido;
    public TextMeshProUGUI textoEstadoGrabacion;
    public AudioSource audioSourceJuego;

    [Header("Efecto Confeti (Sprite Sheet)")]
    public Image imagenConfetti;
    public Sprite[] framesConfetti;
    public float fpsConfetti = 24f;

    [Header("Duración de Animaciones")]
    public float duracionAnimacion = 0.4f;
    public float duracionDeslizamientoUI = 0.6f;

    private List<TarjetaData> listaTarjetas = new List<TarjetaData>();
    private int indiceActual = 0;
    private bool enAnimacion = false;
    private string categoriaActual = "verbos";
    private string dificultadActual = "BASICO";

    // Instancias activas del Prefab en cada slot
    private CartaUICompleta instanciaIzq;
    private CartaUICompleta instanciaCentro;
    private CartaUICompleta instanciaDer;

    // Reconocimiento de Voz
    private KeywordRecognizer keywordRecognizer;
    private bool estaGrabando = false;
    private bool palabraReconocida = false;

    // Posiciones UI Canvas
    private Vector2 posInputCentro, posInputFueraIzq, posInputFueraDer;
    private Vector2 posAudioCentro, posAudioFueraIzq, posAudioFueraDer;

    // Posiciones Cartas
    private Vector2 posIzq, posCentro, posDer, posFueraIzq, posFueraDer;
    private Vector2 tamanoCentro, tamanoPequeno;

    [Header("Progreso de Categoría en Juego")]
    public BarraProgresoUI barraProgresoCategoria;

    [Header("Mini Paneles de Feedback (Correcto / Incorrecto)")]
    public GameObject miniPanelCorrecto;
    public Button botonContinuarCorrecto;

    public GameObject miniPanelIncorrecto;
    public Button botonSeguirIntentando;

    private bool esperandoConfirmacionPanel = false;
    private System.Action accionAlContinuar;
    private bool palabraReveladaEnCartaActual = false;
    void Awake()
    {
        GuardarTransformacionesIniciales();
        InstanciarPrefabsEnSlots();
    }

    void Start()
    {
        if (imagenConfetti != null) imagenConfetti.gameObject.SetActive(false);

        if (inputPalabra != null)
        {
            inputPalabra.onValueChanged.AddListener(OnInputChanged);
            inputPalabra.onSubmit.AddListener(OnInputSubmitted);
        }

        if (botonValidarEscritura != null)
            botonValidarEscritura.onClick.AddListener(ValidarEntradaEscrita);

        if (botonPlayAudio != null)
            botonPlayAudio.onClick.AddListener(ReproducirAudioPalabra);

        if (botonGrabarVoz != null)
            botonGrabarVoz.onClick.AddListener(ToggleGrabarVoz);

        if (botonSaltarPronunciacion != null)
            botonSaltarPronunciacion.onClick.AddListener(SaltarAProximaTarjeta);
        if (miniPanelCorrecto != null) miniPanelCorrecto.SetActive(false);
        if (miniPanelIncorrecto != null) miniPanelIncorrecto.SetActive(false);

        if (botonContinuarCorrecto != null)
            botonContinuarCorrecto.onClick.AddListener(OnClickContinuarCorrecto);

        if (botonSeguirIntentando != null)
            botonSeguirIntentando.onClick.AddListener(OnClickSeguirIntentando);
    }

    void OnDestroy()
    {
        DetenerReconocedor();

        if (inputPalabra != null)
        {
            inputPalabra.onValueChanged.RemoveListener(OnInputChanged);
            inputPalabra.onSubmit.RemoveListener(OnInputSubmitted);
        }
        if (botonContinuarCorrecto != null)
            botonContinuarCorrecto.onClick.RemoveListener(OnClickContinuarCorrecto);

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

        // Paneles UI - Input
        posInputCentro = panelInputContenedor.anchoredPosition;
        posInputFueraIzq = new Vector2(posInputCentro.x - 1200f, posInputCentro.y);
        posInputFueraDer = new Vector2(posInputCentro.x + 1200f, posInputCentro.y);

        // Paneles UI - Audio / Grabación
        posAudioCentro = panelInputContenedor.anchoredPosition;
        posAudioFueraIzq = new Vector2(posAudioCentro.x - 1200f, posAudioCentro.y);
        posAudioFueraDer = new Vector2(posAudioCentro.x + 1200f, posAudioCentro.y);

        panelPronunciacionContenedor.anchoredPosition = posAudioFueraDer;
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

        // Limpiar si había algo previo
        foreach (Transform child in slot) Destroy(child.gameObject);

        GameObject obj = Instantiate(prefabCartaUnica, slot);
        RectTransform rt = obj.GetComponent<RectTransform>();
        if (rt != null)
        {
            // Hacer que el prefab llene exactamente el tamaño del slot (para que crezca/encoja en la animación)
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }

        return obj.GetComponent<CartaUICompleta>();
    }

    private string EnmascararTextoConSignos(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return texto;

        char[] resultado = new char[texto.Length];
        for (int i = 0; i < texto.Length; i++)
        {
            // Conserva espacios para no alterar la longitud visual de frases o palabras compuestas
            resultado[i] = char.IsWhiteSpace(texto[i]) ? texto[i] : '?';
        }
        return new string(resultado);
    }

    private Carta CrearCopiaVisualCarta(Carta original, bool ocultarPalabra, bool ocultarPronunciacion)
    {
        if (original == null) return null;

        return new Carta
        {
            id_carta = original.id_carta,
            id_categoria = original.id_categoria,
            palabra = ocultarPalabra ? EnmascararTextoConSignos(original.palabra) : original.palabra,
            subtitulo = ocultarPronunciacion ? EnmascararTextoConSignos(original.subtitulo) : original.subtitulo,
            significado = original.significado,
            rareza = original.rareza
        };
    }
    public bool IniciarCategoria(string nombreCategoria, string dificultadSeleccionada)
    {
        categoriaActual = nombreCategoria.ToLower();
        dificultadActual = dificultadSeleccionada.ToUpper();
        palabraReveladaEnCartaActual = false;

        CargarDatosDesdeBaseDeDatos(categoriaActual, dificultadActual);

        if (listaTarjetas != null && listaTarjetas.Count > 0)
        {
            indiceActual = 0;
            enAnimacion = false;
            estaGrabando = false;

            if (textoTituloCategoria != null)
            {
                textoTituloCategoria.text = "Write the " + nombreCategoria;
            }

            ResetearPanelesUI(instantaneo: true);
            ActualizarVista();
            ActualizarBarraProgresoActual();
            return true;
        }

        Debug.LogWarning("No tienes cartas pendientes en tu inventario para: " + nombreCategoria + " en nivel " + dificultadActual);
        return false;
    }

    public void DetenerJuego()
    {
        DetenerReconocedor();
        enAnimacion = false;
        estaGrabando = false;
        ResetearPanelesUI(instantaneo: true);
    }

    void CargarDatosDesdeBaseDeDatos(string nombreCategoria, string dificultad)
    {
        listaTarjetas.Clear();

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

        var categoriaDB = conexion.Table<Categoria>()
            .FirstOrDefault(c => c.nombre_categoria.ToLower() == nombreCategoria.ToLower());

        if (categoriaDB != null)
        {
            // Se incluye c.subtitulo para que el Prefab muestre también la pronunciación
            string query = @"
    SELECT DISTINCT c.id_carta, e.id_ejercicio, c.palabra, c.subtitulo, c.significado
    FROM cartas c
    INNER JOIN inventario_cartas i ON c.id_carta = i.id_carta
    INNER JOIN ejercicios e ON c.id_carta = e.id_carta
    LEFT JOIN progreso_ejercicios p ON e.id_ejercicio = p.id_ejercicio AND p.id_usuario = ?
    WHERE i.id_usuario = ? 
      AND c.id_categoria = ? 
      AND e.dificultad = ? 
      AND e.tipo_ejercicio = 'ADIVINA'
      AND i.cantidad > 0
      AND (p.completado IS NULL OR p.completado = 0)
    ORDER BY e.id_ejercicio ASC";

            var cartasDB = conexion.Query<TarjetaDTO>(query, idUsuarioActual, idUsuarioActual, categoriaDB.id_categoria, dificultad.ToUpper());

            foreach (var carta in cartasDB)
            {
                Carta cartaModel = new Carta
                {
                    id_carta = carta.id_carta,
                    palabra = carta.palabra,
                    subtitulo = carta.subtitulo,
                    significado = carta.significado
                };

                listaTarjetas.Add(new TarjetaData
                {
                    id_carta = carta.id_carta,
                    id_ejercicio = carta.id_ejercicio,
                    nombre_imagen = carta.palabra.ToLower(),
                    palabra_correcta = carta.palabra,
                    datosCompletos = cartaModel
                });
            }

            Debug.Log($"Se cargaron {listaTarjetas.Count} cartas pendientes para {nombreCategoria} (Nivel {dificultad})");
        }
        else
        {
            Debug.LogWarning("No se encontró la categoría '" + nombreCategoria + "' en la tabla categorias.");
        }
    }

    private class TarjetaDTO
    {
        public int id_carta { get; set; }
        public int id_ejercicio { get; set; }
        public string palabra { get; set; }
        public string subtitulo { get; set; }
        public string significado { get; set; }
    }

    private void OnInputSubmitted(string texto)
    {
        if (!enAnimacion)
        {
            ValidarEntradaEscrita();
        }
    }

    void ActualizarVista()
    {
        if (listaTarjetas == null || listaTarjetas.Count == 0) return;

        // Carta Central
        slotCentro.gameObject.SetActive(true);
        ConfigurarSlot(instanciaCentro, listaTarjetas[indiceActual],true);

        // Carta Izquierda
        if (indiceActual > 0)
        {
            slotIzq.gameObject.SetActive(true);
            ConfigurarSlot(instanciaIzq, listaTarjetas[indiceActual - 1],false);
        }
        else
        {
            slotIzq.gameObject.SetActive(false);
        }

        // Carta Derecha
        if (indiceActual < listaTarjetas.Count - 1)
        {
            slotDer.gameObject.SetActive(true);
            ConfigurarSlot(instanciaDer, listaTarjetas[indiceActual + 1],false);
        }
        else
        {
            slotDer.gameObject.SetActive(false);
        }

        slotCentro.SetAsLastSibling();

        inputPalabra.text = "";
        SetColorMarco(colorMarcoNormal);
        ActualizarTextoVisual("");
        StartCoroutine(ReactivarFocusInput());
    }

    private void ConfigurarSlot(CartaUICompleta componenteCarta, TarjetaData data, bool esCartaCentral)
    {
        if (componenteCarta == null || data == null) return;

        Sprite spriteCarta = Resources.Load<Sprite>("CartasCanva/" + data.palabra_correcta);
        if (spriteCarta == null)
        {
            spriteCarta = Resources.Load<Sprite>("img/" + categoriaActual + "/" + data.nombre_imagen);
        }
        if (spriteCarta == null)
        {
            spriteCarta = Resources.Load<Sprite>("CartasCanva/Default");
        }

        // Solo la carta central puede revelarse tras acertar; las laterales permanecen ocultas
        bool revelarAhora = esCartaCentral && palabraReveladaEnCartaActual;

        bool ocultarPalabra = !revelarAhora;
        // Si quieres que la pronunciación también se revele al acertar, usa !revelarAhora;
        // si quieres que la pronunciación siga oculta o sirva de pista, ajusta este booleano:
        bool ocultarPronunciacion = !revelarAhora;

        Carta cartaVisual = CrearCopiaVisualCarta(data.datosCompletos, ocultarPalabra, ocultarPronunciacion);
        componenteCarta.ConfigurarCartaCompleta(cartaVisual, spriteCarta);
    }

    IEnumerator ReactivarFocusInput()
    {
        yield return null;
        if (inputPalabra != null && inputPalabra.interactable)
        {
            inputPalabra.ActivateInputField();
        }
    }

    void OnInputChanged(string textoIngresado)
    {
        SetColorMarco(colorMarcoNormal);
        ActualizarTextoVisual(textoIngresado);
    }

    void ActualizarTextoVisual(string textoIngresado)
    {
        if (listaTarjetas == null || listaTarjetas.Count == 0 || textoPantalla == null) return;

        string palabraObjetivo = listaTarjetas[indiceActual].palabra_correcta.Trim().ToUpper();
        string textoUsuario = textoIngresado.ToUpper();

        int longitudCorrecta = palabraObjetivo.Length;
        int longitudEscrita = textoUsuario.Length;

        int limiteLoop = Mathf.Max(longitudCorrecta, longitudEscrita);
        string textoFinal = "";

        for (int i = 0; i < limiteLoop; i++)
        {
            if (i < longitudEscrita)
            {
                textoFinal += $"<u>{textoUsuario[i]}</u> ";
            }
            else
            {
                textoFinal += "_ ";
            }
        }

        textoPantalla.text = textoFinal.TrimEnd();
    }

    public void ValidarEntradaEscrita()
    {
        if (enAnimacion || esperandoConfirmacionPanel) return;

        string textoUsuario = inputPalabra.text.Trim().ToUpper();
        string textoCorrecto = listaTarjetas[indiceActual].palabra_correcta.Trim().ToUpper();

        if (textoUsuario == textoCorrecto)
        {
            SetColorMarco(colorMarcoCorrecto);
            StartCoroutine(FlujoEscrituraCorrecta());
        }
        else
        {
            SetColorMarco(colorMarcoIncorrecto);
            enAnimacion = true;
            MostrarMiniPanelIncorrecto();
        }
    }

    IEnumerator FeedbackErrorEscritura()
    {
        yield return new WaitForSeconds(0.3f);
        inputPalabra.text = "";
        SetColorMarco(colorMarcoNormal);
        ActualizarTextoVisual("");
        StartCoroutine(ReactivarFocusInput());
    }

    IEnumerator FlujoEscrituraCorrecta()
    {
        enAnimacion = true;
        SetColorMarco(colorMarcoCorrecto);

        palabraReveladaEnCartaActual = true;
        if (listaTarjetas != null && listaTarjetas.Count > 0)
        {
            ConfigurarSlot(instanciaCentro, listaTarjetas[indiceActual], true);
        }

        if (inputPalabra != null)
        {
            inputPalabra.DeactivateInputField();
            inputPalabra.interactable = false;
        }

        yield return StartCoroutine(ReproducirConfetti());

        MostrarMiniPanelCorrecto(() =>
        {
            StartCoroutine(CompletarTransicionAAudio());
        });
    }

    private IEnumerator CompletarTransicionAAudio()
    {
        yield return StartCoroutine(TransicionEntrarAudioUI());
        if (textoEstadoGrabacion != null) textoEstadoGrabacion.text = "Listen & Pronounce";
        enAnimacion = false;
    }

    private void SetColorMarco(Color color)
    {
        if (imagenMarcoInput != null)
        {
            imagenMarcoInput.color = color;
        }
    }

    public void ReproducirAudioPalabra()
    {
        string rutaAudio = "audio/" + listaTarjetas[indiceActual].palabra_correcta.ToLower();
        AudioClip clip = Resources.Load<AudioClip>(rutaAudio);

        if (clip != null && audioSourceJuego != null)
        {
            audioSourceJuego.PlayOneShot(clip);
        }
        else
        {
            Debug.LogWarning("No se encontró el archivo de audio en: " + rutaAudio);
        }
    }

    public void ToggleGrabarVoz()
    {
        if (enAnimacion) return;

        if (!estaGrabando)
        {
            StartCoroutine(EscucharPronunciacionPC());
        }
    }

    public void SaltarAProximaTarjeta()
    {
        if (enAnimacion) return;

        DetenerReconocedor();
        estaGrabando = false;

        if (imagenBotonGrabar != null && spriteMicrofonoApagado != null)
        {
            imagenBotonGrabar.sprite = spriteMicrofonoApagado;
        }

        if (textoEstadoGrabacion != null) textoEstadoGrabacion.text = "";

        StartCoroutine(FlujoPronunciacionCorrecta());
    }

    IEnumerator EscucharPronunciacionPC()
    {
        estaGrabando = true;
        palabraReconocida = false;

        if (imagenBotonGrabar != null && spriteMicrofonoEncendido != null)
        {
            imagenBotonGrabar.sprite = spriteMicrofonoEncendido;
        }

        string palabraObjetivo = listaTarjetas[indiceActual].palabra_correcta.Trim().ToLower();

        if (textoEstadoGrabacion != null)
            textoEstadoGrabacion.text = $"Speak Now: \"{palabraObjetivo.ToUpper()}\"...";

        DetenerReconocedor();
        string[] palabrasValidas = new string[] { palabraObjetivo };

        keywordRecognizer = new KeywordRecognizer(palabrasValidas, ConfidenceLevel.Low);
        keywordRecognizer.OnPhraseRecognized += (args) =>
        {
            if (args.text.ToLower() == palabraObjetivo)
            {
                palabraReconocida = true;
            }
        };

        keywordRecognizer.Start();

        float tiempoEspera = 0f;
        while (tiempoEspera < 5f && !palabraReconocida)
        {
            tiempoEspera += Time.deltaTime;
            yield return null;
        }

        DetenerReconocedor();
        estaGrabando = false;

        if (imagenBotonGrabar != null && spriteMicrofonoApagado != null)
        {
            imagenBotonGrabar.sprite = spriteMicrofonoApagado;
        }

        if (palabraReconocida)
        {
            if (textoEstadoGrabacion != null) textoEstadoGrabacion.text = "";
            StartCoroutine(FlujoPronunciacionCorrecta());
        }
        else
        {
            if (textoEstadoGrabacion != null) textoEstadoGrabacion.text = "Try Again!";
            enAnimacion = true;
            MostrarMiniPanelIncorrecto();
        }
    }

    void DetenerReconocedor()
    {
        if (keywordRecognizer != null)
        {
            if (keywordRecognizer.IsRunning)
            {
                keywordRecognizer.Stop();
            }
            keywordRecognizer.Dispose();
            keywordRecognizer = null;
        }
    }

    IEnumerator FlujoPronunciacionCorrecta()
    {
        enAnimacion = true;

        int idUsuarioActual = PlayerPrefs.GetInt("UltimoUsuarioID", 1);
        int idEjercicioCompletado = listaTarjetas[indiceActual].id_ejercicio;

        if (GameDatabaseManager.Instance != null)
        {
            GameDatabaseManager.Instance.RegistrarProgreso(idUsuarioActual, idEjercicioCompletado, true);
            ActualizarBarraProgresoActual();
            Debug.Log($"Progreso registrado en BD para el Ejercicio ID: {idEjercicioCompletado}");
        }

        yield return StartCoroutine(ReproducirConfetti());

        MostrarMiniPanelCorrecto(() =>
        {
            StartCoroutine(AvanzarTrasConfirmarPronunciacion());
        });
    }

    private IEnumerator AvanzarTrasConfirmarPronunciacion()
    {
        if (indiceActual < listaTarjetas.Count - 1)
        {
            StartCoroutine(TransicionEntrarInputUI());
            yield return StartCoroutine(MoverCarruselSiguiente());
        }
        else
        {
            Debug.Log("¡Categoría completada!");
            yield return StartCoroutine(TransicionEntrarInputUI());

            MenuJuego menu = FindObjectOfType<MenuJuego>();
            if (menu != null) menu.MostrarMenuPrincipal();
        }

        if (inputPalabra != null) inputPalabra.interactable = true;
        enAnimacion = false;
    }

    IEnumerator TransicionEntrarAudioUI()
    {
        float tiempo = 0f;
        panelPronunciacionContenedor.anchoredPosition = posAudioFueraDer;

        Vector2 startInput = panelInputContenedor.anchoredPosition;
        Vector2 targetInput = posInputFueraIzq;

        Vector2 startAudio = posAudioFueraDer;
        Vector2 targetAudio = posAudioCentro;

        while (tiempo < duracionDeslizamientoUI)
        {
            tiempo += Time.deltaTime;
            float tRelativo = Mathf.Clamp01(tiempo / duracionDeslizamientoUI);
            float t = tRelativo * tRelativo * (3f - 2f * tRelativo);

            panelInputContenedor.anchoredPosition = Vector2.Lerp(startInput, targetInput, t);
            panelPronunciacionContenedor.anchoredPosition = Vector2.Lerp(startAudio, targetAudio, t);

            yield return null;
        }

        panelInputContenedor.anchoredPosition = targetInput;
        panelPronunciacionContenedor.anchoredPosition = targetAudio;
    }

    IEnumerator TransicionEntrarInputUI()
    {
        float tiempo = 0f;
        panelInputContenedor.anchoredPosition = posInputFueraDer;

        Vector2 startAudio = panelPronunciacionContenedor.anchoredPosition;
        Vector2 targetAudio = posAudioFueraIzq;

        Vector2 startInput = posInputFueraDer;
        Vector2 targetInput = posInputCentro;

        while (tiempo < duracionDeslizamientoUI)
        {
            tiempo += Time.deltaTime;
            float tRelativo = Mathf.Clamp01(tiempo / duracionDeslizamientoUI);
            float t = tRelativo * tRelativo * (3f - 2f * tRelativo);

            panelInputContenedor.anchoredPosition = Vector2.Lerp(startInput, targetInput, t);
            panelPronunciacionContenedor.anchoredPosition = Vector2.Lerp(startAudio, targetAudio, t);

            yield return null;
        }

        panelInputContenedor.anchoredPosition = targetInput;
        panelPronunciacionContenedor.anchoredPosition = targetAudio;
    }
    private void ActualizarBarraProgresoActual()
    {
        if (barraProgresoCategoria == null) return;
        if (GameDatabaseManager.Instance == null || GameDatabaseManager.Instance.Connection == null) return;

        int idUsuarioActual = PlayerPrefs.GetInt("UltimoUsuarioID", 1);

        var (completados, total) = GameDatabaseManager.Instance.ObtenerProgreso(
            idUsuarioActual,
            "ADIVINA",
            dificultadActual,
            categoriaActual
        );

        barraProgresoCategoria.ActualizarProgreso(completados, total);
    }
    void ResetearPanelesUI(bool instantaneo = false)
    {
        if (instantaneo)
        {
            panelInputContenedor.anchoredPosition = posInputCentro;
            panelPronunciacionContenedor.anchoredPosition = posAudioFueraDer;

            if (inputPalabra != null)
            {
                inputPalabra.text = "";
                inputPalabra.interactable = true;
            }

            SetColorMarco(colorMarcoNormal);
            if (textoEstadoGrabacion != null) textoEstadoGrabacion.text = "";

            if (imagenBotonGrabar != null && spriteMicrofonoApagado != null)
            {
                imagenBotonGrabar.sprite = spriteMicrofonoApagado;
            }
        }
        OcultarMiniPanelesFeedback();
    }
    private void MostrarMiniPanelCorrecto(System.Action alPresionarContinuar)
    {
        accionAlContinuar = alPresionarContinuar;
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
        if (inputPalabra != null)
        {
            inputPalabra.DeactivateInputField();
            inputPalabra.interactable = false;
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
        accionAlContinuar = null;

        if (miniPanelCorrecto != null) miniPanelCorrecto.SetActive(false);
        if (miniPanelIncorrecto != null) miniPanelIncorrecto.SetActive(false);
    }

    public void OnClickContinuarCorrecto()
    {
        System.Action callback = accionAlContinuar;
        OcultarMiniPanelesFeedback();
        callback?.Invoke();
    }

    public void OnClickSeguirIntentando()
    {
        OcultarMiniPanelesFeedback();
        enAnimacion = false;

        if (inputPalabra != null && panelInputContenedor.anchoredPosition == posInputCentro)
        {
            inputPalabra.text = "";
            inputPalabra.interactable = true;
            SetColorMarco(colorMarcoNormal);
            ActualizarTextoVisual("");
            StartCoroutine(ReactivarFocusInput());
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
        palabraReveladaEnCartaActual = false;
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