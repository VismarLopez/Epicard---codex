using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if PLATFORM_ANDROID
using UnityEngine.Android;
#endif

[System.Serializable]
public class LineaCancion
{
    public int numeroLinea;
    public float tiempoInicio;
    public float tiempoFin;
    public string texto;
    public int cantidadPalabras;

    public enum Estado { Pendiente, Verde, Naranja, Rojo }
    public Estado estado = Estado.Pendiente;

    public float tiempoConVoz;
    public float picoNivel;
    public float energiaArticulacion; // Mide cambios de amplitud (sílabas vs ruido/tono plano)
    public int cambiosArticulacion;
    public float puntajeObtenido;     // Puntos ganados de esta línea (sobre 100 en total)
}

public class JuegoCancionItem : MonoBehaviour
{
    [Header("Referencias UI")]
    public TMP_Text textoTituloCancion;
    public Image imagenCoverVinilo;
    public TMP_Text textoLetraKaraoke;
    public TMP_Text textoResultadosLineas;
    public ScrollRect scrollLetra;
    public Button botonEscuchar;
    public Button botonCantar;
    public Button botonDetener;

    [Header("Botones de Transición / Resultado (Deslizamiento)")]
    public RectTransform rectBotonCantar;
    public RectTransform rectBotonSiguiente;       // Empieza fuera a la derecha y entra al lugar de Cantar
    public Button botonSiguiente;
    public RectTransform rectBotonVolverIntentar;  // Se desliza hacia su posición visible al terminar
    public Button botonVolverIntentar;
    public float duracionAnimBotones = 0.45f;
    public float offsetFueraPantalla = 900f;

    [Header("Audio Sources (Voz e Instrumental)")]
    public AudioSource audioSource;
    public AudioSource audioSourceVoz;
    public AudioSource audioSourceInstrumental;

    [Range(0f, 1f)] public float volumenVozEscuchar = 1f;
    [Range(0f, 1f)] public float volumenInstrumentalEscuchar = 0.5f;
    [Range(0f, 1f)] public float volumenVozAlCantar = 0.3f;
    [Range(0f, 1f)] public float volumenInstrumentalAlCantar = 1f;

    [Header("Barra de Puntaje en Tiempo Real (0 - 100 pts)")]
    public Slider sliderPuntajeLinea;
    public Image imagenRellenoBarraPuntaje;
    public Color colorPuntajeRojo = new Color32(0xFF, 0x3B, 0x30, 255);      // 0 - 25 pts
    public Color colorPuntajeNaranja = new Color32(0xFF, 0x95, 0x00, 255);   // 26 - 50 pts
    public Color colorPuntajeAmarillo = new Color32(0xFF, 0xCC, 0x00, 255);  // 51 - 75 pts
    public Color colorPuntajeVerde = new Color32(0x34, 0xC7, 0x59, 255);     // 76 - 100 pts

    [Header("Scroll Automático")]
    public bool autoScrollActivo = true;
    public float velocidadAutoScroll = 7f;
    [Range(0.5f, 1f)] public float factorRecorridoScroll = 0.92f;

    [Header("Evaluación de Pronunciación (Offline)")]
    public int sampleRateMic = 16000;
    public float umbralVozDetectada = 0.022f;       // Más estricto para ignorar ruido ambiente leve
    public float umbralVozFuerte = 0.055f;          // Voz clara
    public float umbralCambioSilabico = 0.014f;    // Variación entre sílabas/palabras
    public float margenFinLinea = 0.30f;
    public float puntajeMinimoAprobacion = 50f;     // Superar 50 pts para ganar el nivel
    public bool avanzarAutomaticoAlTerminar = false;

    private readonly List<LineaCancion> lineas = new List<LineaCancion>();

    private AudioClip clipVoz;
    private AudioClip clipInstrumental;
    private AudioClip clipMicrofono;
    private string dispositivoMicrofono;

    private string dificultadActual;
    private string generoActual;
    private string tituloActual;

    private bool reproduciendo = false;
    private bool modoCantar = false;
    private int indiceLineaActiva = -1;
    private float scrollObjetivoNormalizado = 1f;
    private float nivelAnteriorMicro = 0f;
    private float puntajeTotalActual = 0f;

    // Posiciones de botones para animaciones
    private Vector2 posCantarInicial, posCantarIzquierda;
    private Vector2 posSiguienteVisible, posSiguienteDerecha;
    private Vector2 posReintentarVisible, posReintentarDerecha;
    private bool posicionesBotonesGuardadas = false;

    private void Awake()
    {
        if (audioSourceVoz == null) audioSourceVoz = audioSource;
        if (audioSourceInstrumental == null) audioSourceInstrumental = audioSource;
        GuardarPosicionesBotones();
    }

    private void Start()
    {
        if (botonEscuchar != null) botonEscuchar.onClick.AddListener(Escuchar);
        if (botonCantar != null) botonCantar.onClick.AddListener(Cantar);
        if (botonDetener != null) botonDetener.onClick.AddListener(Detener);

        if (botonSiguiente != null) botonSiguiente.onClick.AddListener(OnClickSiguienteCancion);
        if (botonVolverIntentar != null) botonVolverIntentar.onClick.AddListener(Cantar);

        ResetearEstadoVisualBotones(instantaneo: true);
    }

    private void GuardarPosicionesBotones()
    {
        if (posicionesBotonesGuardadas) return;

        if (rectBotonCantar != null)
        {
            posCantarInicial = rectBotonCantar.anchoredPosition;
            posCantarIzquierda = new Vector2(posCantarInicial.x - offsetFueraPantalla, posCantarInicial.y);
        }

        if (rectBotonSiguiente != null)
        {
            posSiguienteVisible = rectBotonCantar != null ? rectBotonCantar.anchoredPosition : rectBotonSiguiente.anchoredPosition;
            posSiguienteDerecha = new Vector2(posSiguienteVisible.x + offsetFueraPantalla, rectBotonSiguiente.anchoredPosition.y);
        }

        if (rectBotonVolverIntentar != null)
        {
            posReintentarVisible = rectBotonVolverIntentar.anchoredPosition;
            posReintentarDerecha = new Vector2(posReintentarVisible.x + offsetFueraPantalla, posReintentarVisible.y);
        }

        posicionesBotonesGuardadas = true;
    }

    private void ResetearEstadoVisualBotones(bool instantaneo)
    {
        GuardarPosicionesBotones();

        if (rectBotonCantar != null)
        {
            rectBotonCantar.gameObject.SetActive(true);
            if (instantaneo) rectBotonCantar.anchoredPosition = posCantarInicial;
        }

        if (rectBotonSiguiente != null)
        {
            if (instantaneo)
            {
                rectBotonSiguiente.anchoredPosition = posSiguienteDerecha;
                rectBotonSiguiente.gameObject.SetActive(false);
              
            }
        }

        if (rectBotonVolverIntentar != null)
        {
            if (instantaneo)
            {
                rectBotonVolverIntentar.anchoredPosition = posReintentarDerecha;
                rectBotonVolverIntentar.gameObject.SetActive(false);
                
            }
        }
    }

    private IEnumerator AnimarBotonesAlFinalizar(bool ganoNivel)
    {
        GuardarPosicionesBotones();

        RectTransform botonEntrante = ganoNivel ? rectBotonSiguiente : rectBotonVolverIntentar;
        RectTransform botonNoUsado = ganoNivel ? rectBotonVolverIntentar : rectBotonSiguiente;

        Vector2 posEntranteDestino = ganoNivel ? posSiguienteVisible : posReintentarVisible;
        Vector2 posEntranteInicio = ganoNivel ? posSiguienteDerecha : posReintentarDerecha;

        if (botonNoUsado != null)
        {
            botonNoUsado.gameObject.SetActive(false);
            botonNoUsado.anchoredPosition = ganoNivel ? posReintentarDerecha : posSiguienteDerecha;
        }

        if (botonEntrante != null)
        {
            botonEntrante.gameObject.SetActive(true);
            botonEntrante.anchoredPosition = posEntranteInicio;
        }

        float tiempo = 0f;
        while (tiempo < duracionAnimBotones)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tiempo / duracionAnimBotones));

            if (rectBotonCantar != null)
                rectBotonCantar.anchoredPosition = Vector2.Lerp(posCantarInicial, posCantarIzquierda, t);

            if (botonEntrante != null)
                botonEntrante.anchoredPosition = Vector2.Lerp(posEntranteInicio, posEntranteDestino, t);

            yield return null;
        }

        if (rectBotonCantar != null)
        {
            rectBotonCantar.anchoredPosition = posCantarIzquierda;
            rectBotonCantar.gameObject.SetActive(false);
        }

        if (botonEntrante != null)
            botonEntrante.anchoredPosition = posEntranteDestino;
    }

    private void OnClickSiguienteCancion()
    {
        Detener();
        CarruselMusica carrusel = FindObjectOfType<CarruselMusica>();
        if (carrusel != null)
        {
            carrusel.SiguienteCancion();
        }
    }

    private void Update()
    {
        if (autoScrollActivo && scrollLetra != null && reproduciendo && lineas.Count > 1)
        {
            scrollLetra.verticalNormalizedPosition = Mathf.Lerp(
                scrollLetra.verticalNormalizedPosition,
                scrollObjetivoNormalizado,
                Time.deltaTime * velocidadAutoScroll
            );
        }
    }

    public void ConfigurarCancion(
        string dificultad,
        string genero,
        string titulo,
        string spriteCover,
        string rutaAudioVoz,
        string brutoLetraLineas,
        string rutaAudioInstrumental = null)
    {
        Detener();

        dificultadActual = dificultad;
        generoActual = genero;
        tituloActual = titulo;

        if (textoTituloCancion != null) textoTituloCancion.text = titulo;

        if (imagenCoverVinilo != null && !string.IsNullOrEmpty(spriteCover))
        {
            Sprite cover = Resources.Load<Sprite>("covers/" + spriteCover);
            if (cover != null) imagenCoverVinilo.sprite = cover;
        }

        clipVoz = !string.IsNullOrEmpty(rutaAudioVoz)
            ? Resources.Load<AudioClip>(rutaAudioVoz)
            : null;

        string rutaInst = !string.IsNullOrEmpty(rutaAudioInstrumental)
            ? rutaAudioInstrumental
            : (!string.IsNullOrEmpty(rutaAudioVoz) ? rutaAudioVoz + "_instrumental" : null);

        clipInstrumental = !string.IsNullOrEmpty(rutaInst)
            ? Resources.Load<AudioClip>(rutaInst)
            : null;

        if (clipInstrumental == null) clipInstrumental = clipVoz;

        ParsearLineas(brutoLetraLineas);
        puntajeTotalActual = 0f;
        ActualizarBarraPuntajeEnVivo();
        if (textoResultadosLineas != null) textoResultadosLineas.text = "";
        DibujarLetraPorLineas(modo: "normal");
        ForzarActualizacionScroll(1f);
        ResetearEstadoVisualBotones(instantaneo: true);
    }

    // Formato esperado: [1.50:Texto de la linea]|[4.20:Siguiente linea]
    private void ParsearLineas(string bruto)
    {
        lineas.Clear();
        if (string.IsNullOrWhiteSpace(bruto)) return;

        MatchCollection matches = Regex.Matches(bruto, @"\[([0-9]+(?:\.[0-9]+)?)\s*:\s*([^\[\]|]+)\]");
        int contador = 1;

        for (int i = 0; i < matches.Count; i++)
        {
            if (!float.TryParse(matches[i].Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float inicio))
                continue;

            string textoLinea = matches[i].Groups[2].Value.Trim();
            if (string.IsNullOrEmpty(textoLinea)) continue;

            int palabrasCount = textoLinea.Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length;

            lineas.Add(new LineaCancion
            {
                numeroLinea = contador++,
                tiempoInicio = inicio,
                tiempoFin = inicio + 3.0f,
                texto = textoLinea,
                cantidadPalabras = Mathf.Max(1, palabrasCount),
                estado = LineaCancion.Estado.Pendiente
            });
        }

        for (int i = 0; i < lineas.Count; i++)
        {
            if (i < lineas.Count - 1)
                lineas[i].tiempoFin = Mathf.Max(lineas[i].tiempoInicio + 0.5f, lineas[i + 1].tiempoInicio);
            else
                lineas[i].tiempoFin = lineas[i].tiempoInicio + 3.5f;
        }
    }

    public void Escuchar()
    {
        StartCoroutine(IniciarFlujo(esCantar: false));
    }

    public void Cantar()
    {
        StartCoroutine(IniciarFlujo(esCantar: true));
    }

    private IEnumerator IniciarFlujo(bool esCantar)
    {
        Detener();

        AudioClip clipReferencia = esCantar ? (clipInstrumental ?? clipVoz) : (clipVoz ?? clipInstrumental);
        if (clipReferencia == null) yield break;

        modoCantar = esCantar;
        puntajeTotalActual = 0f;
        ActualizarBarraPuntajeEnVivo();
        nivelAnteriorMicro = 0f;

        foreach (var l in lineas)
        {
            l.estado = LineaCancion.Estado.Pendiente;
            l.tiempoConVoz = 0f;
            l.picoNivel = 0f;
            l.energiaArticulacion = 0f;
            l.cambiosArticulacion = 0;
            l.puntajeObtenido = 0f;
        }

        if (textoResultadosLineas != null)
        {
            textoResultadosLineas.text = modoCantar ? $"Pronuncia cada línea (Meta: > {puntajeMinimoAprobacion:0} pts)" : "";
        }

        if (modoCantar)
        {
#if PLATFORM_ANDROID
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                Permission.RequestUserPermission(Permission.Microphone);
                float espera = 0f;
                while (!Permission.HasUserAuthorizedPermission(Permission.Microphone) && espera < 8f)
                {
                    espera += Time.deltaTime;
                    yield return null;
                }
            }
#endif
            if (Microphone.devices != null && Microphone.devices.Length > 0)
            {
                dispositivoMicrofono = Microphone.devices[0];
                int segs = Mathf.CeilToInt(clipReferencia.length) + 5;
                clipMicrofono = Microphone.Start(dispositivoMicrofono, false, segs, sampleRateMic);
            }
        }

        ConfigurarYReproducirAudios(esCantar);

        reproduciendo = true;
        indiceLineaActiva = -1;
        ForzarActualizacionScroll(1f);

        yield return StartCoroutine(RutinaKaraokePorLineas());
    }

    private void ConfigurarYReproducirAudios(bool esCantar)
    {
        bool mismosSources = (audioSourceVoz == audioSourceInstrumental);

        if (mismosSources)
        {
            if (audioSourceVoz != null)
            {
                audioSourceVoz.clip = esCantar ? (clipInstrumental ?? clipVoz) : (clipVoz ?? clipInstrumental);
                audioSourceVoz.volume = esCantar ? volumenInstrumentalAlCantar : volumenVozEscuchar;
                audioSourceVoz.time = 0f;
                audioSourceVoz.Play();
            }
            return;
        }

        if (audioSourceVoz != null && clipVoz != null)
        {
            audioSourceVoz.clip = clipVoz;
            audioSourceVoz.volume = esCantar ? volumenVozAlCantar : volumenVozEscuchar;
            audioSourceVoz.time = 0f;
            audioSourceVoz.Play();
        }

        if (audioSourceInstrumental != null && clipInstrumental != null)
        {
            audioSourceInstrumental.clip = clipInstrumental;
            audioSourceInstrumental.volume = esCantar ? volumenInstrumentalAlCantar : volumenInstrumentalEscuchar;
            audioSourceInstrumental.time = 0f;
            audioSourceInstrumental.Play();
        }
    }

    private bool EstaReproduciendoAudio()
    {
        
        bool vozActiva = audioSourceVoz != null && audioSourceVoz.isPlaying;
        bool instActiva = audioSourceInstrumental != null && audioSourceInstrumental.isPlaying;
        return vozActiva || instActiva;
    }

    private float ObtenerTiempoActual()
    {
        if (audioSourceInstrumental != null && audioSourceInstrumental.isPlaying)
            return audioSourceInstrumental.time;
        if (audioSourceVoz != null && audioSourceVoz.isPlaying)
            return audioSourceVoz.time;
        return 0f;
    }

    public void Detener()
    {
        GestorAudioJuego.Instance?.ReproducirTap();
        reproduciendo = false;
        modoCantar = false;
        indiceLineaActiva = -1;

        StopAllCoroutines();

        if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
        if (audioSourceVoz != null && audioSourceVoz.isPlaying) audioSourceVoz.Stop();
        if (audioSourceInstrumental != null && audioSourceInstrumental.isPlaying) audioSourceInstrumental.Stop();

        ApagarMicrofono();
        DibujarLetraPorLineas(modo: "normal");
        ForzarActualizacionScroll(1f);
        ResetearEstadoVisualBotones(instantaneo: true);
    }

    private void ApagarMicrofono()
    {
        if (!string.IsNullOrEmpty(dispositivoMicrofono) && Microphone.IsRecording(dispositivoMicrofono))
        {
            Microphone.End(dispositivoMicrofono);
        }

        if (clipMicrofono != null)
        {
            Destroy(clipMicrofono);
            clipMicrofono = null;
        }
    }

    private IEnumerator RutinaKaraokePorLineas()
    {
        while (reproduciendo && EstaReproduciendoAudio())
        {
            float tActual = ObtenerTiempoActual();
            float nivelVoz = modoCantar ? LeerNivelEnTiempo(tActual) : 0f;
            float deltaArticulacion = modoCantar ? Mathf.Abs(nivelVoz - nivelAnteriorMicro) : 0f;
            nivelAnteriorMicro = nivelVoz;

            for (int i = 0; i < lineas.Count; i++)
            {
                LineaCancion linea = lineas[i];

                if (tActual >= linea.tiempoInicio && i != indiceLineaActiva)
                {
                    indiceLineaActiva = i;
                    ActualizarObjetivoScroll(i);
                }

                if (modoCantar && tActual >= linea.tiempoInicio && tActual <= linea.tiempoFin + margenFinLinea)
                {
                    if (nivelVoz > linea.picoNivel) linea.picoNivel = nivelVoz;

                    if (nivelVoz >= umbralVozDetectada)
                    {
                        linea.tiempoConVoz += Time.deltaTime;
                        linea.energiaArticulacion += deltaArticulacion;

                        if (deltaArticulacion >= umbralCambioSilabico)
                        {
                            linea.cambiosArticulacion++;
                        }
                    }
                }
                else if (modoCantar && tActual > linea.tiempoFin + margenFinLinea && linea.estado == LineaCancion.Estado.Pendiente)
                {
                    EvaluarLinea(linea);
                    RecalcularPuntajeTotal();
                    ActualizarResumenLineas();
                }
            }

            DibujarLetraPorLineas(modo: "vivo");
            yield return null;
        }

        reproduciendo = false;

        if (modoCantar)
        {
            foreach (var linea in lineas)
            {
                if (linea.estado == LineaCancion.Estado.Pendiente)
                {
                    EvaluarLinea(linea);
                }
            }

            ApagarMicrofono();
            RecalcularPuntajeTotal();
            DibujarLetraPorLineas(modo: "final");
            ActualizarResumenLineas();

            bool ganoNivel = puntajeTotalActual > puntajeMinimoAprobacion;

            if (ganoNivel)
            {
                string clave = $"Musica_{dificultadActual}_{generoActual}_{tituloActual}_Completada";
                PlayerPrefs.SetInt(clave, 1);
                PlayerPrefs.Save();

                MenuJuego menu = FindObjectOfType<MenuJuego>();
                if (menu != null)
                {
                    menu.ActualizarTodasLasBarrasProgreso();
                }
            }

            if (avanzarAutomaticoAlTerminar && ganoNivel)
            {
                CarruselMusica carrusel = FindObjectOfType<CarruselMusica>();
                if (carrusel != null)
                {
                    carrusel.SiguienteCancion();
                }
            }
            else
            {
                yield return StartCoroutine(AnimarBotonesAlFinalizar(ganoNivel));
            }
        }
        else
        {
            DibujarLetraPorLineas(modo: "normal");
            ForzarActualizacionScroll(1f);
            ResetearEstadoVisualBotones(instantaneo: true);
        }

        modoCantar = false;
    }

    // Evalúa cada línea exigiendo pronunciación/articulación real y cobertura acorde a la longitud de la línea
    private void EvaluarLinea(LineaCancion linea)
    {
        float pesoLinea = lineas.Count > 0 ? (100f / lineas.Count) : 0f;
        float duracion = Mathf.Max(0.5f, linea.tiempoFin - linea.tiempoInicio);
        float proporcionVoz = Mathf.Clamp01(linea.tiempoConVoz / duracion);

        // Exigencia mínima de articulación según cuántas palabras tiene la línea
        int cambiosMinimosAceptables = Mathf.Max(2, linea.cantidadPalabras);
        bool hayArticulacionReal = linea.cambiosArticulacion >= cambiosMinimosAceptables && linea.picoNivel >= umbralVozDetectada;

        // Sin voz o solo un sonido/ruido aislado sin articulación -> ROJO (0 pts)
        if (!hayArticulacionReal || linea.tiempoConVoz < 0.25f)
        {
            linea.estado = LineaCancion.Estado.Rojo;
            linea.puntajeObtenido = 0f;
            return;
        }

        // Buena cobertura vocal y articulación clara en la mayor parte de la línea -> VERDE (100% del valor de la línea)
        bool coberturaCompleta = proporcionVoz >= 0.45f && linea.picoNivel >= umbralVozFuerte && linea.cambiosArticulacion >= cambiosMinimosAceptables + 1;
        if (coberturaCompleta)
        {
            linea.estado = LineaCancion.Estado.Verde;
            linea.puntajeObtenido = pesoLinea;
            return;
        }

        // Pronunciación parcial / mayoría razonable pero incompleta -> NARANJA (50% del valor de la línea)
        linea.estado = LineaCancion.Estado.Naranja;
        linea.puntajeObtenido = pesoLinea * 0.5f;
    }

    private void RecalcularPuntajeTotal()
    {
        float suma = 0f;
        foreach (var l in lineas)
        {
            if (l.estado != LineaCancion.Estado.Pendiente)
            {
                suma += l.puntajeObtenido;
            }
        }
        puntajeTotalActual = Mathf.Clamp(suma, 0f, 100f);
        ActualizarBarraPuntajeEnVivo();
    }

    private void ActualizarObjetivoScroll(int idxLinea)
    {
        if (lineas.Count <= 1)
        {
            scrollObjetivoNormalizado = 1f;
            return;
        }

        float progreso = Mathf.Clamp01((float)idxLinea / (lineas.Count - 1));
        scrollObjetivoNormalizado = Mathf.Clamp01(1f - (progreso * factorRecorridoScroll));
    }

    private void ForzarActualizacionScroll(float posicionNormalizada)
    {
        scrollObjetivoNormalizado = Mathf.Clamp01(posicionNormalizada);
        if (scrollLetra == null) return;

        if (scrollLetra.content != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollLetra.content);
        }

        scrollLetra.verticalNormalizedPosition = scrollObjetivoNormalizado;
    }

    private void ActualizarResumenLineas()
    {
        if (textoResultadosLineas == null || lineas.Count == 0) return;

        float valorPorLinea = 100f / lineas.Count;
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"Valor por línea: {valorPorLinea:0.0} pts ({lineas.Count} líneas)");

        foreach (var linea in lineas)
        {
            if (linea.estado == LineaCancion.Estado.Pendiente) continue;

            string etiqueta = linea.estado == LineaCancion.Estado.Verde ? "Bien (Verde)" :
                             linea.estado == LineaCancion.Estado.Naranja ? "Regular (Naranja)" :
                             "Mal/Sin voz (Rojo)";

            sb.AppendLine($"Línea {linea.numeroLinea}: +{linea.puntajeObtenido:0.0} pts - {etiqueta}");
        }

        if (!reproduciendo && modoCantar)
        {
            bool aprobado = puntajeTotalActual > puntajeMinimoAprobacion;
            string estadoNivel = aprobado
                ? $"<color=#00FF00><b>NIVEL GANADO ({puntajeTotalActual:0.0} / 100 pts)</b></color>"
                : $"<color=#FF4444><b>NO SUPERADO ({puntajeTotalActual:0.0} / 100 pts - Necesitas > {puntajeMinimoAprobacion:0} pts)</b></color>";
            sb.AppendLine(estadoNivel);
        }
        else
        {
            sb.AppendLine($"<b>Puntaje actual: {puntajeTotalActual:0.0} / 100 pts</b>");
        }

        textoResultadosLineas.text = sb.ToString().TrimEnd();
    }

    private float LeerNivelEnTiempo(float segundos)
    {
        if (clipMicrofono == null || string.IsNullOrEmpty(dispositivoMicrofono) || !Microphone.IsRecording(dispositivoMicrofono))
            return 0f;

        int posActual = Microphone.GetPosition(dispositivoMicrofono);
        if (posActual <= 0) return 0f;

        int ventana = Mathf.Max(64, Mathf.RoundToInt(0.08f * clipMicrofono.frequency));
        int objetivo = Mathf.Clamp(Mathf.RoundToInt(segundos * clipMicrofono.frequency), 0, posActual - 1);
        int inicio = Mathf.Max(0, objetivo - ventana);
        int cantidad = Mathf.Min(ventana, posActual - inicio);
        if (cantidad <= 0) return 0f;

        float[] muestras = new float[cantidad * clipMicrofono.channels];
        clipMicrofono.GetData(muestras, inicio);

        float suma = 0f;
        for (int i = 0; i < muestras.Length; i++)
        {
            suma += muestras[i] * muestras[i];
        }

        return Mathf.Sqrt(suma / muestras.Length);
    }

    private void DibujarLetraPorLineas(string modo)
    {
        if (textoLetraKaraoke == null) return;
        StringBuilder sb = new StringBuilder();

        for (int i = 0; i < lineas.Count; i++)
        {
            LineaCancion l = lineas[i];
            string lineaFormateada = l.texto;

            if (modo == "vivo")
            {
                if (i == indiceLineaActiva)
                    lineaFormateada = $"<b><color=#FFFF00>{l.texto}</color></b>";
                else if (l.estado == LineaCancion.Estado.Verde)
                    lineaFormateada = $"<color=#00FF00>{l.texto}</color>";
                else if (l.estado == LineaCancion.Estado.Naranja)
                    lineaFormateada = $"<color=#FF8800>{l.texto}</color>";
                else if (l.estado == LineaCancion.Estado.Rojo)
                    lineaFormateada = $"<color=#FF4444>{l.texto}</color>";
            }
            else if (modo == "final")
            {
                if (l.estado == LineaCancion.Estado.Verde)
                    lineaFormateada = $"<color=#00FF00>{l.texto}</color>";
                else if (l.estado == LineaCancion.Estado.Naranja)
                    lineaFormateada = $"<color=#FF8800>{l.texto}</color>";
                else
                    lineaFormateada = $"<color=#FF4444>{l.texto}</color>";
            }

            sb.AppendLine(lineaFormateada);
        }

        textoLetraKaraoke.text = sb.ToString().TrimEnd();
    }

    private void ActualizarBarraPuntajeEnVivo()
    {
        float puntajeClampeado = Mathf.Clamp(puntajeTotalActual, 0f, 100f);

        if (sliderPuntajeLinea != null)
        {
            sliderPuntajeLinea.minValue = 0f;
            sliderPuntajeLinea.maxValue = 100f;
            sliderPuntajeLinea.value = puntajeClampeado;
        }

        if (imagenRellenoBarraPuntaje != null)
        {
            imagenRellenoBarraPuntaje.fillAmount = puntajeClampeado / 100f;
            imagenRellenoBarraPuntaje.color = ObtenerColorPorPuntaje(puntajeClampeado);
        }
    }

    private Color ObtenerColorPorPuntaje(float puntos)
    {
        if (puntos <= 25f)
        {
            float t = puntos / 25f;
            return Color.Lerp(colorPuntajeRojo, colorPuntajeNaranja, t);
        }
        if (puntos <= 50f)
        {
            float t = (puntos - 25f) / 25f;
            return Color.Lerp(colorPuntajeNaranja, colorPuntajeAmarillo, t);
        }
        if (puntos <= 75f)
        {
            float t = (puntos - 50f) / 25f;
            return Color.Lerp(colorPuntajeAmarillo, colorPuntajeVerde, t);
        }
        return colorPuntajeVerde;
    }
    private void OnDisable()
    {
        Detener();
    }

    private void OnDestroy()
    {
        ApagarMicrofono();
    }
}