using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class ControladorJuegoOracion : MonoBehaviour
{
    [Header("Referencias Generales")]
    public MenuJuego menuJuego;
    public Canvas canvasPrincipal;

    [Header("Carrusel Horizontal (ScrollRect + Barra Indicadora)")]
    public GameObject prefabCarta800x500;
    public ScrollRect scrollCartas;
    public RectTransform contenidoCartas;
    public RectTransform barraFondo;
    public RectTransform thumbVerde;
    [Tooltip("Si es true, ajusta el ancho del thumb verde según el contenido; si es false, mantiene su ancho y se desliza.")]
    public bool ajustarAnchoThumbSegunContenido = false;

    [Header("Contenedores de Fichas")]
    public GameObject prefabFicha;
    public RectTransform contenedorFichasDisponibles;
    public RectTransform contenedorRespuesta;
    public RectTransform capaArrastre;

    private RectTransform espaciadorInsercion;

    [Header("UI de Validación")]
    public Button botonComprobar;
    public Button botonSiguiente;
    public TMP_Text textoFeedback;
    public TMP_Text textoTraduccion;

    [Header("Minipaneles de Resultado")]
    public GameObject minipanelCorrecto;
    public Button botonSiguienteCorrecto;
    public Button botonSalirCorrecto;

    public GameObject minipanelIncorrecto;
    public Button botonReintentarIncorrecto;
    public Button botonSalirIncorrecto;

    public float duracionAnimacionPanel = 0.28f;
    [Tooltip("Desplazamiento vertical relativo a la posición del botón verificar.")]
    public float offsetYMinipanel = 0f;

    private Coroutine corrutinaAnimacionPanel;
    private Ejercicio ejercicioActual;
    private readonly List<GameObject> cartasInstanciadas = new List<GameObject>();
    private readonly List<FichaArrastrableOracion> fichasInstanciadas = new List<FichaArrastrableOracion>();

    [Header("Distribución en 2 Filas")]
    public float separacionHorizontalFichas = 12f;
    public float separacionVerticalFilas = 12f;

    void Awake()
    {
        if (canvasPrincipal == null)
            canvasPrincipal = GetComponentInParent<Canvas>();

        if (botonComprobar != null)
        {
            botonComprobar.onClick.RemoveAllListeners();
            botonComprobar.onClick.AddListener(ComprobarOracion);
        }

        if (botonSiguiente != null)
        {
            botonSiguiente.onClick.RemoveAllListeners();
            botonSiguiente.onClick.AddListener(SiguienteOracion);
        }

        ConfigurarBotonesMinipaneles();
        OcultarMinipaneles();
    }

    private void ConfigurarBotonesMinipaneles()
    {
        if (botonSiguienteCorrecto != null)
        {
            botonSiguienteCorrecto.onClick.RemoveAllListeners();
            botonSiguienteCorrecto.onClick.AddListener(SiguienteOracion);
        }

        if (botonSalirCorrecto != null)
        {
            botonSalirCorrecto.onClick.RemoveAllListeners();
            botonSalirCorrecto.onClick.AddListener(SalirAlMenu);
        }

        if (botonReintentarIncorrecto != null)
        {
            botonReintentarIncorrecto.onClick.RemoveAllListeners();
            botonReintentarIncorrecto.onClick.AddListener(VolverAIntentar);
        }

        if (botonSalirIncorrecto != null)
        {
            botonSalirIncorrecto.onClick.RemoveAllListeners();
            botonSalirIncorrecto.onClick.AddListener(SalirAlMenu);
        }
    }

    private void OcultarMinipaneles()
    {
        if (corrutinaAnimacionPanel != null)
        {
            StopCoroutine(corrutinaAnimacionPanel);
            corrutinaAnimacionPanel = null;
        }

        if (minipanelCorrecto != null)
            minipanelCorrecto.SetActive(false);

        if (minipanelIncorrecto != null)
            minipanelIncorrecto.SetActive(false);
    }

    private void MostrarMinipanelDeslizante(GameObject panel)
    {
        if (panel == null) return;

        OcultarMinipaneles();
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();

        RectTransform panelRT = panel.GetComponent<RectTransform>();
        if (panelRT == null) return;

        Canvas.ForceUpdateCanvases();

        float yDestino = CalcularYDestinoJuntoAVerificar(panelRT);
        float altoCanvas = canvasPrincipal != null
            ? canvasPrincipal.GetComponent<RectTransform>().rect.height
            : Screen.height;

        float yInicial = -(altoCanvas * 0.5f) - (panelRT.rect.height * 0.5f) - 40f;

        Vector2 posActual = panelRT.anchoredPosition;
        posActual.y = yInicial;
        panelRT.anchoredPosition = posActual;

        corrutinaAnimacionPanel = StartCoroutine(AnimarPanelDesdeAbajo(panelRT, yInicial, yDestino));
    }

    private float CalcularYDestinoJuntoAVerificar(RectTransform panelRT)
    {
        if (botonComprobar == null || panelRT.parent == null)
            return offsetYMinipanel;

        RectTransform botonRT = botonComprobar.GetComponent<RectTransform>();
        RectTransform padrePanelRT = panelRT.parent as RectTransform;
        if (botonRT == null || padrePanelRT == null)
            return offsetYMinipanel;

        Camera cam = (canvasPrincipal != null && canvasPrincipal.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvasPrincipal.worldCamera
            : null;

        Vector3 centroMundoBoton = botonRT.TransformPoint(botonRT.rect.center);
        Vector2 pantallaBoton = RectTransformUtility.WorldToScreenPoint(cam, centroMundoBoton);

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(padrePanelRT, pantallaBoton, cam, out Vector2 localEnPadre))
        {
            return localEnPadre.y + offsetYMinipanel;
        }

        return offsetYMinipanel;
    }

    private System.Collections.IEnumerator AnimarPanelDesdeAbajo(RectTransform panelRT, float yInicio, float yFin)
    {
        float tiempo = 0f;
        float duracion = Mathf.Max(0.05f, duracionAnimacionPanel);

        while (tiempo < duracion)
        {
            if (panelRT == null) yield break;

            tiempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tiempo / duracion);
            // Curva suave (ease-out cúbica) para que frene con naturalidad
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);

            Vector2 pos = panelRT.anchoredPosition;
            pos.y = Mathf.Lerp(yInicio, yFin, easeOut);
            panelRT.anchoredPosition = pos;

            yield return null;
        }

        if (panelRT != null)
        {
            Vector2 posFinal = panelRT.anchoredPosition;
            posFinal.y = yFin;
            panelRT.anchoredPosition = posFinal;
        }

        corrutinaAnimacionPanel = null;
    }

    void Update()
    {
        if (scrollCartas != null && thumbVerde != null && barraFondo != null)
        {
            ActualizarBarraIndicadoraScroll();
        }
    }

    public void CargarEjercicioActual()
    {
        LimpiarEscenaOracion();
        OcultarMinipaneles();

        int idEjercicio = PlayerPrefs.GetInt("IdEjercicioActual", -1);
        var db = GameDatabaseManager.Instance;

        if (idEjercicio == -1 || db == null || db.Connection == null)
        {
            Debug.LogWarning("ControladorJuegoOracion: No hay IdEjercicioActual válido o la BD no está lista.");
            return;
        }

        ejercicioActual = db.ObtenerEjercicioPorId(idEjercicio);
        if (ejercicioActual == null)
        {
            Debug.LogWarning($"ControladorJuegoOracion: No se encontró el ejercicio ID {idEjercicio}.");
            return;
        }

        ResetearUI();
        CargarCartasEnScroll(db.ObtenerCartasDeOracion(idEjercicio));
        CargarFichas(db.ObtenerFichasDeOracion(idEjercicio));
    }

    private void ResetearUI()
    {
        OcultarMinipaneles();
        if (textoFeedback != null) textoFeedback.text = "";
        if (textoTraduccion != null) textoTraduccion.text = "";
        if (botonComprobar != null) botonComprobar.interactable = true;
        if (botonSiguiente != null) botonSiguiente.gameObject.SetActive(false);
    }

    // ==========================================
    // 1. SCROLL DE CARTAS + BARRA VERDE
    // ==========================================
    private void CargarCartasEnScroll(List<Carta> cartas)
    {
        if (cartas == null || prefabCarta800x500 == null || contenidoCartas == null) return;

        for (int i = 0; i < cartas.Count; i++)
        {
            Carta carta = cartas[i];
            if (carta == null) continue;

            GameObject go = Instantiate(prefabCarta800x500, contenidoCartas);
            go.transform.localScale = Vector3.one;

            Sprite spriteCarta = CargarSpriteDeCarta(carta);
            string numeroVisible = (i + 1).ToString("00");

            CartaUICompleta cartaUI = go.GetComponent<CartaUICompleta>();
            if (cartaUI != null)
            {
                cartaUI.ConfigurarCartaCompleta(
                    cartaDatos: carta,
                    spriteIlustracion: spriteCarta,
                    numeroCarta: numeroVisible
                );
            }

            cartasInstanciadas.Add(go);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(contenidoCartas);
        Canvas.ForceUpdateCanvases();

        if (scrollCartas != null)
        {
            scrollCartas.horizontalNormalizedPosition = 0f;
        }

        ActualizarBarraIndicadoraScroll();
    }

    private Sprite CargarSpriteDeCarta(Carta carta)
    {
        if (carta == null || string.IsNullOrWhiteSpace(carta.palabra))
            return Resources.Load<Sprite>("CartasCanva/Default");

        string palabra = carta.palabra.Trim();

        Sprite sprite = Resources.Load<Sprite>("CartasCanva/" + palabra);
        if (sprite == null)
        {
            sprite = Resources.Load<Sprite>("CartasCanva/" + palabra.ToLower());
        }
        if (sprite == null)
        {
            // Respaldo buscando en subcarpetas de img/ si aplica
            sprite = Resources.Load<Sprite>("img/" + palabra.ToLower());
        }
        if (sprite == null)
        {
            sprite = Resources.Load<Sprite>("CartasCanva/Default");
        }

        return sprite;
    }

    public void ActualizarBarraIndicadoraScroll()
    {
        if (scrollCartas == null || thumbVerde == null || barraFondo == null) return;

        if (contenidoCartas != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(contenidoCartas);

        float anchoContenido = contenidoCartas != null ? contenidoCartas.rect.width : 0f;
        float anchoViewport = scrollCartas.viewport != null ? scrollCartas.viewport.rect.width : 0f;

        bool hayCartas = cartasInstanciadas != null && cartasInstanciadas.Count > 0;
        if (!hayCartas)
        {
            barraFondo.gameObject.SetActive(false);
            return;
        }

        barraFondo.gameObject.SetActive(true);

        float anchoFondo = barraFondo.rect.width;
        if (anchoFondo <= 1f) return;

        if (ajustarAnchoThumbSegunContenido && anchoContenido > 0f && anchoViewport > 0f)
        {
            float proporcionVisible = Mathf.Clamp01(anchoViewport / anchoContenido);
            float anchoThumb = Mathf.Clamp(anchoFondo * proporcionVisible, 30f, anchoFondo);
            thumbVerde.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, anchoThumb);
        }

        float anchoThumbActual = thumbVerde.rect.width;
        float recorridoMaximo = Mathf.Max(0f, anchoFondo - anchoThumbActual);
        float progreso = Mathf.Clamp01(scrollCartas.horizontalNormalizedPosition);

        float inicioX = -anchoFondo * 0.5f + anchoThumbActual * 0.5f;
        Vector2 pos = thumbVerde.anchoredPosition;
        pos.x = inicioX + (recorridoMaximo * progreso);
        thumbVerde.anchoredPosition = pos;
    }

    public void ActualizarIndicadorDeslizante(float progresoNormalizado)
    {
        if (barraFondo == null || thumbVerde == null) return;

        float anchoFondo = barraFondo.rect.width;
        float anchoIndicador = thumbVerde.rect.width;
        if (anchoFondo <= 0f || anchoIndicador <= 0f) return;

        float recorrido = Mathf.Max(0f, anchoFondo - anchoIndicador);
        float inicioIzquierda = -anchoFondo * 0.5f + anchoIndicador * 0.5f;
        float t = Mathf.Clamp01(progresoNormalizado);

        Vector2 pos = thumbVerde.anchoredPosition;
        pos.x = inicioIzquierda + (recorrido * t);
        thumbVerde.anchoredPosition = pos;
    }

    private void CargarFichas(List<FichaOracion> fichas)
    {
        if (fichas == null || prefabFicha == null || contenedorFichasDisponibles == null) return;

        System.Random rng = new System.Random();
        var mezcladas = fichas.OrderBy(_ => rng.Next()).ToList();

        foreach (var ficha in mezcladas)
        {
            GameObject go = Instantiate(prefabFicha, contenedorFichasDisponibles);
            go.transform.localScale = Vector3.one;

            var fichaUI = go.GetComponent<FichaArrastrableOracion>();
            if (fichaUI == null) fichaUI = go.AddComponent<FichaArrastrableOracion>();

            fichaUI.Inicializar(ficha, this, canvasPrincipal);
            fichasInstanciadas.Add(fichaUI);
        }

        RefrescarContenedores();
        StartCoroutine(RefrescarContenedoresSiguienteFrame());
    }

    private System.Collections.IEnumerator RefrescarContenedoresSiguienteFrame()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        RefrescarContenedores();
    }

    public bool EstaSobreRespuesta(PointerEventData eventData)
    {
        return contenedorRespuesta != null &&
               RectTransformUtility.RectangleContainsScreenPoint(contenedorRespuesta, eventData.position, eventData.pressEventCamera);
    }

    public bool EstaSobreDisponibles(PointerEventData eventData)
    {
        return contenedorFichasDisponibles != null &&
               RectTransformUtility.RectangleContainsScreenPoint(contenedorFichasDisponibles, eventData.position, eventData.pressEventCamera);
    }

    public int CalcularIndiceInsercion(float punteroX, RectTransform fichaArrastrada)
    {
        if (contenedorRespuesta == null) return 0;

        int indice = 0;
        for (int i = 0; i < contenedorRespuesta.childCount; i++)
        {
            Transform hijo = contenedorRespuesta.GetChild(i);
            if (hijo == fichaArrastrada.transform) continue;
            if (punteroX > hijo.position.x) indice++;
        }
        return indice;
    }

    public void MoverEnRespuesta(RectTransform ficha, int indice)
    {
        if (contenedorRespuesta == null || ficha == null) return;

        if (ficha.parent != contenedorRespuesta)
        {
            ficha.SetParent(contenedorRespuesta, false);
            ficha.localScale = Vector3.one;
        }

        int maxIdx = Mathf.Max(0, contenedorRespuesta.childCount - 1);
        ficha.SetSiblingIndex(Mathf.Clamp(indice, 0, maxIdx));
    }

    public void EnviarFichaARespuesta(FichaArrastrableOracion ficha)
    {
        if (ficha == null || contenedorRespuesta == null) return;
        int finalIdx = contenedorRespuesta.childCount;
        SoltarEnRespuesta(ficha, finalIdx);
    }

    public void SoltarEnRespuesta(FichaArrastrableOracion ficha, int indice)
    {
        if (ficha == null || contenedorRespuesta == null) return;

        ficha.EstaEnRespuesta = true;
        ficha.SetEstadoHuecoGris(false);
        MoverEnRespuesta(ficha.GetComponent<RectTransform>(), indice);
        RefrescarContenedores();
    }

    public void SoltarEnDisponibles(FichaArrastrableOracion ficha)
    {
        if (ficha == null || contenedorFichasDisponibles == null) return;

        ficha.EstaEnRespuesta = false;
        ficha.SetEstadoHuecoGris(false);
        ficha.transform.SetParent(contenedorFichasDisponibles, false);
        ficha.transform.localScale = Vector3.one;
        RefrescarContenedores();
    }

    public void RefrescarContenedores()
    {
        AcomodarEnDosFilas(contenedorRespuesta);
        AcomodarEnDosFilas(contenedorFichasDisponibles);
    }

    private void AcomodarEnDosFilas(RectTransform contenedor)
    {
        if (contenedor == null) return;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(contenedor);

        Rect rectContenedor = contenedor.rect;
        float anchoDisponible = rectContenedor.width;
        float altoContenedor = rectContenedor.height;
        if (anchoDisponible <= 1f || altoContenedor <= 1f) return;

        List<RectTransform> elementos = new List<RectTransform>();
        float maxAltoItem = 65f;

        for (int i = 0; i < contenedor.childCount; i++)
        {
            Transform hijo = contenedor.GetChild(i);
            if (!hijo.gameObject.activeSelf) continue;
            if (espaciadorInsercion != null && hijo == espaciadorInsercion && !espaciadorInsercion.gameObject.activeSelf) continue;

            RectTransform itemRT = hijo.GetComponent<RectTransform>();
            if (itemRT == null) continue;

            elementos.Add(itemRT);
            float h = ObtenerAltoElemento(itemRT);
            if (h > maxAltoItem) maxAltoItem = h;
        }

        if (elementos.Count == 0) return;

        float margenIzq = separacionHorizontalFichas;
        float margenSup = separacionVerticalFilas;

        // Fila 0 arriba, Fila 1 debajo de la Fila 0
        float yFila0 = rectContenedor.yMax - margenSup - (maxAltoItem * 0.5f);
        float yFila1 = yFila0 - maxAltoItem - separacionVerticalFilas;

        int filaActual = 0;
        float xActualIzquierda = rectContenedor.xMin + margenIzq;
        float limiteDerecho = rectContenedor.xMax - margenIzq;

        for (int i = 0; i < elementos.Count; i++)
        {
            RectTransform item = elementos[i];
            float anchoItem = ObtenerAnchoElemento(item);

            // Si no cabe en la fila 0 y aún estamos en la fila 0, pasamos a la fila 1
            if (filaActual == 0 && i > 0 && (xActualIzquierda + anchoItem) > limiteDerecho)
            {
                filaActual = 1;
                xActualIzquierda = rectContenedor.xMin + margenIzq;
            }

            item.anchorMin = new Vector2(0.5f, 0.5f);
            item.anchorMax = new Vector2(0.5f, 0.5f);
            item.pivot = new Vector2(0.5f, 0.5f);
            item.localScale = Vector3.one;

            float centroX = xActualIzquierda + (anchoItem * 0.5f);
            float posY = (filaActual == 0) ? yFila0 : yFila1;

            item.anchoredPosition = new Vector2(centroX, posY);
            xActualIzquierda += anchoItem + separacionHorizontalFichas;
        }
    }

    private float ObtenerAnchoElemento(RectTransform item)
    {
        var le = item.GetComponent<LayoutElement>();
        if (le != null && le.preferredWidth > 0f) return le.preferredWidth;
        return item.rect.width > 0f ? item.rect.width : 150f;
    }

    private float ObtenerAltoElemento(RectTransform item)
    {
        var le = item.GetComponent<LayoutElement>();
        if (le != null && le.preferredHeight > 0f) return le.preferredHeight;
        return item.rect.height > 0f ? item.rect.height : 65f;
    }

    public void ComprobarOracion()
    {
        if (ejercicioActual == null || contenedorRespuesta == null) return;

        var colocadas = new List<FichaArrastrableOracion>();
        for (int i = 0; i < contenedorRespuesta.childCount; i++)
        {
            var f = contenedorRespuesta.GetChild(i).GetComponent<FichaArrastrableOracion>();
            if (f != null && f.Datos != null) colocadas.Add(f);
        }

        if (colocadas.Count == 0)
        {
            if (textoFeedback != null) textoFeedback.text = "Arrastrá fichas al contenedor de respuesta.";
            return;
        }

        bool correcta = EsOrdenValido(colocadas) || EsTextoValido(colocadas, ejercicioActual.texto_correcto);

        int idUsuario = PlayerPrefs.GetInt("UltimoUsuarioID", 1);
        var db = GameDatabaseManager.Instance;
        if (db != null && db.Connection != null)
            db.RegistrarProgreso(idUsuario, ejercicioActual.id_ejercicio, correcta);

        OcultarMinipaneles();

        if (correcta)
        {
            if (textoFeedback != null) textoFeedback.text = "¡Correcto!";
            if (textoTraduccion != null && !string.IsNullOrWhiteSpace(ejercicioActual.traduccion))
                textoTraduccion.text = ejercicioActual.traduccion;
            if (botonComprobar != null) botonComprobar.interactable = false;
            GestorAudioJuego.Instance?.ReproducirCorrecto();
            if (minipanelCorrecto != null)
                MostrarMinipanelDeslizante(minipanelCorrecto);
            else if (botonSiguiente != null)
                botonSiguiente.gameObject.SetActive(true);
        }
        else
        {
            GestorAudioJuego.Instance?.ReproducirIncorrecto();
            if (textoFeedback != null) textoFeedback.text = "Orden incorrecto, probá de nuevo.";
            if (minipanelIncorrecto != null)
                MostrarMinipanelDeslizante(minipanelIncorrecto);
        }
    }


    private void VolverAIntentar()
    {
        OcultarMinipaneles();
        if (botonComprobar != null) botonComprobar.interactable = true;
    }

    private void SalirAlMenu()
    {
        GestorAudioJuego.Instance?.ReproducirTap();
        OcultarMinipaneles();
        if (menuJuego != null)
        {
            menuJuego.ActualizarTodasLasBarrasProgreso();
            menuJuego.VolverDesdeMinijuegoOraciones();
        }
    }

    private bool EsOrdenValido(List<FichaArrastrableOracion> colocadas)
    {
        var fichasEsperadas = GameDatabaseManager.Instance.ObtenerFichasDeOracion(ejercicioActual.id_ejercicio);
        if (fichasEsperadas == null || fichasEsperadas.Count == 0) return false;
        if (colocadas.Count != fichasEsperadas.Count) return false;

        for (int i = 0; i < colocadas.Count; i++)
        {
            int esperado = colocadas[i].Datos.orden_correcto;
            if (esperado != i + 1 && esperado != i) return false;
        }
        return true;
    }

    private bool EsTextoValido(List<FichaArrastrableOracion> colocadas, string textoCorrecto)
    {
        if (string.IsNullOrWhiteSpace(textoCorrecto)) return false;

        var sb = new StringBuilder();
        for (int i = 0; i < colocadas.Count; i++)
        {
            if (i > 0) sb.Append(" ");
            sb.Append(colocadas[i].Datos.texto_ficha.Trim());
        }

        string armado = string.Join(" ", sb.ToString().Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries));
        string esperado = string.Join(" ", textoCorrecto.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries));
        return string.Equals(armado, esperado, System.StringComparison.OrdinalIgnoreCase);
    }

    private void SiguienteOracion()
    {
        OcultarMinipaneles();
        if (menuJuego != null)
        {
            menuJuego.ActualizarTodasLasBarrasProgreso();
            menuJuego.JugarOraciones();
        }
    }

    private void LimpiarEscenaOracion()
    {
        OcultarEspaciador();

        foreach (var c in cartasInstanciadas)
        {
            if (c != null)
            {
                c.transform.SetParent(null, false);
                Destroy(c);
            }
        }
        cartasInstanciadas.Clear();

        foreach (var f in fichasInstanciadas)
        {
            if (f != null)
            {
                f.transform.SetParent(null, false);
                Destroy(f.gameObject);
            }
        }
        fichasInstanciadas.Clear();
    }


    private RectTransform ObtenerOcrearEspaciador(RectTransform fichaReferencia)
    {
        if (contenedorRespuesta == null) return null;

        if (espaciadorInsercion == null)
        {
            GameObject go = new GameObject("EspaciadorInsercion", typeof(RectTransform), typeof(LayoutElement));
            espaciadorInsercion = go.GetComponent<RectTransform>();
            espaciadorInsercion.SetParent(contenedorRespuesta, false);
        }

        var le = espaciadorInsercion.GetComponent<LayoutElement>();
        if (le != null && fichaReferencia != null)
        {
            float ancho = fichaReferencia.rect.width > 0f ? fichaReferencia.rect.width : 160f;
            float alto = fichaReferencia.rect.height > 0f ? fichaReferencia.rect.height : 70f;

            var fichaLE = fichaReferencia.GetComponent<LayoutElement>();
            if (fichaLE != null)
            {
                if (fichaLE.preferredWidth > 0f) ancho = fichaLE.preferredWidth;
                if (fichaLE.preferredHeight > 0f) alto = fichaLE.preferredHeight;
            }

            le.preferredWidth = ancho;
            le.preferredHeight = alto;
        }

        espaciadorInsercion.localScale = Vector3.one;
        espaciadorInsercion.gameObject.SetActive(true);
        return espaciadorInsercion;
    }

    public void OcultarEspaciador()
    {
        if (espaciadorInsercion != null)
        {
            espaciadorInsercion.gameObject.SetActive(false);
            if (transform != null)
                espaciadorInsercion.SetParent(transform, false);
        }
    }

    public int CalcularIndiceInsercionEnRespuesta(Vector2 posicionPantalla, Camera camara, RectTransform fichaIgnorada)
    {
        if (contenedorRespuesta == null) return 0;

        List<Transform> candidatos = new List<Transform>();
        for (int i = 0; i < contenedorRespuesta.childCount; i++)
        {
            Transform hijo = contenedorRespuesta.GetChild(i);
            if (!hijo.gameObject.activeSelf) continue;
            if (hijo == fichaIgnorada.transform) continue;
            if (espaciadorInsercion != null && hijo == espaciadorInsercion) continue;
            candidatos.Add(hijo);
        }

        if (candidatos.Count == 0) return 0;

        float toleranciaFila = 35f;
        var filas = candidatos
            .GroupBy(t => Mathf.Round(t.position.y / toleranciaFila))
            .OrderByDescending(g => g.Key)
            .ToList();

        int indiceAcumulado = 0;

        foreach (var fila in filas)
        {
            float yFila = fila.Average(t => t.position.y);
            var ordenadosX = fila.OrderBy(t => t.position.x).ToList();

            if (posicionPantalla.y > yFila + toleranciaFila * 0.5f)
            {
                return indiceAcumulado;
            }

            if (Mathf.Abs(posicionPantalla.y - yFila) <= toleranciaFila * 0.5f)
            {
                for (int i = 0; i < ordenadosX.Count; i++)
                {
                    if (posicionPantalla.x < ordenadosX[i].position.x)
                    {
                        return indiceAcumulado + i;
                    }
                }
                return indiceAcumulado + ordenadosX.Count;
            }

            indiceAcumulado += ordenadosX.Count;
        }

        return indiceAcumulado;
    }

    public void ActualizarPrevisualizacionInsercion(RectTransform fichaArrastrada, PointerEventData eventData)
    {
        if (contenedorRespuesta == null || fichaArrastrada == null) return;

        RectTransform espaciador = ObtenerOcrearEspaciador(fichaArrastrada);
        if (espaciador == null) return;

        if (espaciador.parent != contenedorRespuesta)
        {
            espaciador.SetParent(contenedorRespuesta, false);
            espaciador.localScale = Vector3.one;
        }

        int indice = CalcularIndiceInsercionEnRespuesta(eventData.position, eventData.pressEventCamera, fichaArrastrada);
        int maxIdx = Mathf.Max(0, contenedorRespuesta.childCount - 1);
        espaciador.SetSiblingIndex(Mathf.Clamp(indice, 0, maxIdx));

        AcomodarEnDosFilas(contenedorRespuesta);
    }

    public int ObtenerIndiceEspaciadorYLimpiar()
    {
        int idx = 0;
        if (espaciadorInsercion != null && espaciadorInsercion.parent == contenedorRespuesta)
        {
            idx = espaciadorInsercion.GetSiblingIndex();
        }
        OcultarEspaciador();
        return idx;
    }

    public void FijarFichaEnIndice(FichaArrastrableOracion ficha, int indice)
    {
        if (ficha == null || contenedorRespuesta == null) return;

        RectTransform rt = ficha.GetComponent<RectTransform>();
        ficha.EstaEnRespuesta = true;
        ficha.SetEstadoHuecoGris(false);

        rt.SetParent(contenedorRespuesta, false);
        rt.localScale = Vector3.one;

        int maxIdx = Mathf.Max(0, contenedorRespuesta.childCount - 1);
        rt.SetSiblingIndex(Mathf.Clamp(indice, 0, maxIdx));

        RefrescarContenedores();
    }


}
