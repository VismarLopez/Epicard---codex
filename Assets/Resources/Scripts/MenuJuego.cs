using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;

[System.Serializable]
public class GrupoPestanas
{
    public string nombreGrupo;
    public Button[] botones;
    public int indiceInicial = 0;
}

public class MenuJuego : MonoBehaviour
{
    [Header("Paneles de Navegación Inferior (0: Tienda, 1: Multimedia, 2: Home, 3: Ejercicios, 4: Coleccion)")]
    public RectTransform[] panelesSecciones;
    public float velocidadDeslizamiento = 0.35f;
    private int indiceActual = 2; // Empieza por defecto en Home (Índice 2)
    private int ultimoPanelSeccionIndice = 2; // Último panel de sección visitado
    private bool estaAnimando = false;
    private float anchoPantalla;
    [System.Serializable]
    public struct EntradaBarraProgreso
    {
        public string etiquetaDebug;
        public BarraProgresoUI barra;
        public string tipoEjercicio;      // "ADIVINA", "ORACION", "PREGUNTA"
        public string nombreCategoria;      // Ej: "Verbos", o vacío si no aplica
        public bool filtrarPorDificultad;   // Si es true, usa dificultadFija si está definida; si no, usa dificultadActual
        public string dificultadFija;       // Ej: "BASICO", "MEDIO", "AVANZADO" (dejar vacío para usar dificultadActual)
    }
    [Header("Barras de Progreso (Cartas / Oraciones / Preguntas)")]
    public EntradaBarraProgreso[] barrasProgreso;

    [Header("Botones de la Barra Inferior (Efecto Escala)")]
    public RectTransform[] botonesSecciones;
    public Vector3 escalaNormal = Vector3.one;
    public Vector3 escalaSeleccionada = new Vector3(1.2f, 1.2f, 1f);

    [Header("Pestañas Superiores (Tipo píldora: Activo azul / Inactivo blanco)")]
    public GrupoPestanas[] gruposPestanas;
    public Color colorPildoraActiva = new Color32(0x33, 0x50, 0x5B, 255);
    public Color colorPildoraInactiva = Color.white;
    public Color colorTextoPildoraActiva = Color.white;
    public Color colorTextoPildoraInactiva = new Color32(0x33, 0x50, 0x5B, 255);

    [Header("Contenedores de Categorías (Oraciones / Preguntas)")]
    public GameObject panelCategoriasOraciones;
    public GameObject panelCategoriasPreguntas;

    [Header("Paneles de Estado de Juego y Multimedia")]
    public GameObject panelJuego;            // Panel de juego de cartas (Adivina)
    public GameObject panelJuegoOraciones;   // Panel del minijuego de oraciones
    public GameObject panelPregunta;         // Panel principal para el juego de preguntas
    public GameObject panelMusica;           // Panel para la sección de música / carrusel

    [Header("Referencias UI (Usuario)")]
    public TMP_Text textoNombreUsuario;

    [Header("Referencias a Controladores de Juegos")]
    public CarruselJuego carruselJuego;
    public CarruselPreguntas carruselPreguntas;
    public CarruselMusica carruselMusica;
    public ControladorJuegoOracion controladorJuegoOracion;

    // ==========================================
    // UNA SOLA VARIABLE UNIFICADA PARA LA DIFICULTAD
    // ==========================================
    private string dificultadActual = "BASICO";
    private string categoriaSeleccionada = "Verbos"; // Categoría por defecto para cartas

    void Start()
    {
        anchoPantalla = Screen.width;
        InicializarPanelesNavegacion();
        InicializarGruposPestanas();
        CargarInformacionUsuario();
        ActualizarTodasLasBarrasProgreso();
    }

    private void InicializarPanelesNavegacion()
    {
        ultimoPanelSeccionIndice = indiceActual;

        for (int i = 0; i < panelesSecciones.Length; i++)
        {
            if (panelesSecciones[i] == null) continue;

            Vector2 pos = panelesSecciones[i].anchoredPosition;
            if (i == indiceActual)
            {
                pos.x = 0;
                panelesSecciones[i].gameObject.SetActive(true);
            }
            else if (i < indiceActual)
            {
                pos.x = -anchoPantalla;
                panelesSecciones[i].gameObject.SetActive(false);
            }
            else
            {
                pos.x = anchoPantalla;
                panelesSecciones[i].gameObject.SetActive(false);
            }
            panelesSecciones[i].anchoredPosition = pos;
        }

        ActualizarEscalaBotonesInstantanea(indiceActual);

        // Por defecto activo el panel de categorías de oraciones
        if (panelCategoriasOraciones != null) panelCategoriasOraciones.SetActive(true);
        if (panelCategoriasPreguntas != null) panelCategoriasPreguntas.SetActive(false);

        if (panelJuego != null) panelJuego.SetActive(false);
        if (panelJuegoOraciones != null) panelJuegoOraciones.SetActive(false);
        if (panelPregunta != null) panelPregunta.SetActive(false);
        if (panelMusica != null) panelMusica.SetActive(false);
    }

    // ==========================================
    // GRUPOS DE PESTAÑAS (DIFICULTAD / MODO)
    // ==========================================
    private void InicializarGruposPestanas()
    {
        if (gruposPestanas == null) return;

        for (int g = 0; g < gruposPestanas.Length; g++)
        {
            GrupoPestanas grupo = gruposPestanas[g];
            if (grupo == null || grupo.botones == null || grupo.botones.Length == 0) continue;

            int indiceSeguro = Mathf.Clamp(grupo.indiceInicial, 0, grupo.botones.Length - 1);

            for (int b = 0; b < grupo.botones.Length; b++)
            {
                Button btn = grupo.botones[b];
                if (btn == null) continue;

                int indiceCapturado = b;
                int grupoCapturado = g;
                btn.onClick.AddListener(() => SeleccionarPestanaEnGrupo(grupoCapturado, indiceCapturado));
            }

            AplicarEstadoVisualGrupo(g, indiceSeguro);
        }
    }

    public void SeleccionarPestanaEnGrupo(int indiceGrupo, int indiceBotonActivo)
    {
        if (gruposPestanas == null || indiceGrupo < 0 || indiceGrupo >= gruposPestanas.Length) return;
        AplicarEstadoVisualGrupo(indiceGrupo, indiceBotonActivo);
    }

    private void AplicarEstadoVisualGrupo(int indiceGrupo, int indiceBotonActivo)
    {
        GrupoPestanas grupo = gruposPestanas[indiceGrupo];
        if (grupo == null || grupo.botones == null) return;

        for (int i = 0; i < grupo.botones.Length; i++)
        {
            Button btn = grupo.botones[i];
            if (btn == null) continue;

            bool esActivo = (i == indiceBotonActivo);
            Color fondo = esActivo ? colorPildoraActiva : colorPildoraInactiva;
            Color texto = esActivo ? colorTextoPildoraActiva : colorTextoPildoraInactiva;

            Image img = btn.GetComponent<Image>();
            if (img != null) img.color = fondo;

            TMP_Text tmp = btn.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) tmp.color = texto;

            Text txt = btn.GetComponentInChildren<Text>(true);
            if (txt != null) txt.color = texto;
        }
    }

    public void CambiarSeccion(int nuevoIndice)
    {
        if (estaAnimando || nuevoIndice == indiceActual) return;
        if (nuevoIndice < 0 || nuevoIndice >= panelesSecciones.Length) return;

        if (carruselJuego != null) carruselJuego.DetenerJuego();
        if (carruselMusica != null) carruselMusica.DetenerCarruselMusica();

        OcultarTodosLosPanelesExtras();

        ultimoPanelSeccionIndice = nuevoIndice;
        StartCoroutine(DeslizarPanelesRutina(indiceActual, nuevoIndice));
        indiceActual = nuevoIndice;
    }

    private IEnumerator DeslizarPanelesRutina(int indiceAntiguo, int indiceNuevo)
    {
        estaAnimando = true;
        GestorAudioJuego.Instance?.ReproducirTap();

        RectTransform panelSaliente = panelesSecciones[indiceAntiguo];
        RectTransform panelEntrante = panelesSecciones[indiceNuevo];

        float direccion = (indiceNuevo > indiceAntiguo) ? 1f : -1f;

        panelEntrante.anchoredPosition = new Vector2(direccion * anchoPantalla, panelEntrante.anchoredPosition.y);
        panelEntrante.gameObject.SetActive(true);

        StartCoroutine(AnimarEscalaBotones(indiceNuevo));

        float tiempo = 0f;
        Vector2 posInicialSaliente = panelSaliente.anchoredPosition;
        Vector2 posInicialEntrante = panelEntrante.anchoredPosition;

        Vector2 posFinalSaliente = new Vector2(-direccion * anchoPantalla, posInicialSaliente.y);
        Vector2 posFinalEntrante = new Vector2(0, posInicialEntrante.y);

        while (tiempo < velocidadDeslizamiento)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, tiempo / velocidadDeslizamiento);

            panelSaliente.anchoredPosition = Vector2.Lerp(posInicialSaliente, posFinalSaliente, t);
            panelEntrante.anchoredPosition = Vector2.Lerp(posInicialEntrante, posFinalEntrante, t);

            yield return null;
        }

        panelSaliente.anchoredPosition = posFinalSaliente;
        panelSaliente.gameObject.SetActive(false);
        panelEntrante.anchoredPosition = posFinalEntrante;

        estaAnimando = false;
    }

    private void ActualizarEscalaBotonesInstantanea(int indiceActivo)
    {
        if (botonesSecciones == null) return;

        for (int i = 0; i < botonesSecciones.Length; i++)
        {
            if (botonesSecciones[i] != null)
            {
                botonesSecciones[i].localScale = (i == indiceActivo) ? escalaSeleccionada : escalaNormal;
            }
        }
    }

    private IEnumerator AnimarEscalaBotones(int indiceActivo)
    {
        if (botonesSecciones == null || botonesSecciones.Length == 0) yield break;

        Vector3[] escalasIniciales = new Vector3[botonesSecciones.Length];
        Vector3[] escalasDestino = new Vector3[botonesSecciones.Length];

        for (int i = 0; i < botonesSecciones.Length; i++)
        {
            if (botonesSecciones[i] != null)
            {
                escalasIniciales[i] = botonesSecciones[i].localScale;
                escalasDestino[i] = (i == indiceActivo) ? escalaSeleccionada : escalaNormal;
            }
        }

        float tiempo = 0f;
        while (tiempo < velocidadDeslizamiento)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, tiempo / velocidadDeslizamiento);

            for (int i = 0; i < botonesSecciones.Length; i++)
            {
                if (botonesSecciones[i] != null)
                {
                    botonesSecciones[i].localScale = Vector3.Lerp(escalasIniciales[i], escalasDestino[i], t);
                }
            }

            yield return null;
        }

        for (int i = 0; i < botonesSecciones.Length; i++)
        {
            if (botonesSecciones[i] != null)
            {
                botonesSecciones[i].localScale = escalasDestino[i];
            }
        }
    }

    private void CargarInformacionUsuario()
    {
        if (textoNombreUsuario != null)
        {
            string nombreUsuario = PlayerPrefs.GetString("UltimoUsuarioNombre", "Jugador");

            int idUsuario = PlayerPrefs.GetInt("UltimoUsuarioID", -1);
            if (idUsuario != -1 && GameDatabaseManager.Instance != null && GameDatabaseManager.Instance.Connection != null)
            {
                var usuarioDB = GameDatabaseManager.Instance.Connection.Table<Usuario>()
                    .FirstOrDefault(u => u.id_usuario == idUsuario);

                if (usuarioDB != null)
                {
                    nombreUsuario = usuarioDB.nombre;
                }
            }

            textoNombreUsuario.text = nombreUsuario;
        }
    }

    // ==========================================
    // ALTERNAR CATEGORÍAS DE ORACIONES Y PREGUNTAS
    // ==========================================
    public void MostrarCategoriasOraciones()
    {
        GestorAudioJuego.Instance?.ReproducirTap();
        if (panelCategoriasOraciones != null) panelCategoriasOraciones.SetActive(true);
        if (panelCategoriasPreguntas != null) panelCategoriasPreguntas.SetActive(false);
        ActualizarTodasLasBarrasProgreso();
    }

    public void MostrarCategoriasPreguntas()
    {
        GestorAudioJuego.Instance?.ReproducirTap();
        if (panelCategoriasPreguntas != null) panelCategoriasPreguntas.SetActive(true);
        if (panelCategoriasOraciones != null) panelCategoriasOraciones.SetActive(false);
        ActualizarTodasLasBarrasProgreso();
    }
    // ==========================================
    // MÉTODO ÚNICO PARA CAMBIAR LA DIFICULTAD GLOBAL
    // ==========================================
    public void SeleccionarDificultad(string nivel)
    {
        if (string.IsNullOrWhiteSpace(nivel)) return;

        dificultadActual = nivel.Trim().ToUpper();
        Debug.Log("Dificultad global seleccionada para todos los modos: " + dificultadActual);

        ActualizarTodasLasBarrasProgreso();

        if (panelMusica != null && panelMusica.activeSelf)
        {
            AbrirModuloMusica();
        }
    }

    public void SeleccionarCategoria(string nombreCategoria)
    {
        categoriaSeleccionada = nombreCategoria;
        Debug.Log("Categoría seleccionada: " + categoriaSeleccionada);
    }

    // ==========================================
    // INICIAR CARTA ADIVINA
    // ==========================================
    public void JugarConDificultadSeleccionada()
    {
        if (carruselJuego == null)
        {
            Debug.LogError("Error: No se ha asignado la referencia a CarruselJuego en el Inspector.");
            return;
        }

        bool exito = carruselJuego.IniciarCategoria(categoriaSeleccionada, dificultadActual);

        if (exito)
        {
            OcultarTodosLosPanelesExtras();
            if (panelJuego != null) panelJuego.SetActive(true);
        }
        else
        {
            Debug.LogWarning("No hay cartas disponibles para la categoría: " + categoriaSeleccionada + " con dificultad " + dificultadActual);
        }
    }

    // ==========================================
    // INICIAR JUEGO DE PREGUNTAS
    // ==========================================
    public void JugarPreguntasConDificultadSeleccionada()
    {
        if (carruselPreguntas == null)
        {
            Debug.LogError("Error: No se ha asignado la referencia a CarruselPreguntas en el Inspector.");
            return;
        }

        bool exito = carruselPreguntas.IniciarCategoriaPreguntas(categoriaSeleccionada, dificultadActual);

        if (exito)
        {
            OcultarTodosLosPanelesExtras();
            if (panelPregunta != null) panelPregunta.SetActive(true);
            Debug.Log("Panel de Pregunta activado e inicializado.");
        }
        else
        {
            Debug.LogWarning("No hay preguntas disponibles para la categoría: " + categoriaSeleccionada + " con dificultad " + dificultadActual);
        }
    }

    // ==========================================
    // INICIAR MÓDULO DE MÚSICA (CARRUSEL)
    // ==========================================
    public void AbrirModuloMusica()
    {
        if (carruselMusica == null)
        {
            Debug.LogError("Error: No se ha asignado la referencia a CarruselMusica en el Inspector.");
            return;
        }

        bool exito = carruselMusica.IniciarMusicaPorDificultad(dificultadActual);

        if (exito)
        {
            OcultarTodosLosPanelesExtras();
            if (panelMusica != null) panelMusica.SetActive(true);
            Debug.Log("Módulo de música abierto con éxito usando dificultad: " + dificultadActual);
        }
        else
        {
            Debug.LogWarning("No hay canciones disponibles para la dificultad: " + dificultadActual);
        }
    }
    public void ActualizarTodasLasBarrasProgreso()
    {
        if (barrasProgreso == null) return;
        if (GameDatabaseManager.Instance == null || GameDatabaseManager.Instance.Connection == null) return;

        int idUsuarioActual = PlayerPrefs.GetInt("UltimoUsuarioID", 1);

        foreach (var item in barrasProgreso)
        {
            if (item.barra == null) continue;

            string dif = null;
            if (item.filtrarPorDificultad)
            {
                dif = !string.IsNullOrWhiteSpace(item.dificultadFija)
                    ? item.dificultadFija.Trim().ToUpper()
                    : dificultadActual;
            }

            string cat = string.IsNullOrWhiteSpace(item.nombreCategoria) ? null : item.nombreCategoria;

            var (completados, total) = GameDatabaseManager.Instance.ObtenerProgreso(
                idUsuarioActual,
                item.tipoEjercicio,
                dif,
                cat
            );

            item.barra.ActualizarProgreso(completados, total);
        }
    }

    // ==========================================
    // MÉTODOS PARA EL MINIJUEGO DE ORACIONES
    // ==========================================
    public void JugarOraciones()
    {
        int idUsuarioActual = PlayerPrefs.GetInt("UltimoUsuarioID", 1);

        string query = @"
            SELECT e.* 
            FROM ejercicios e
            LEFT JOIN progreso_ejercicios p ON e.id_ejercicio = p.id_ejercicio AND p.id_usuario = ?
            WHERE e.tipo_ejercicio = 'ORACION' AND e.dificultad = ? AND (p.completado IS NULL OR p.completado = 0)
            ORDER BY e.id_ejercicio ASC
            LIMIT 1";

        var ejercicioPendiente = GameDatabaseManager.Instance.Connection.Query<Ejercicio>(query, idUsuarioActual, dificultadActual).FirstOrDefault();

        if (ejercicioPendiente != null)
        {
            PlayerPrefs.SetInt("IdEjercicioActual", ejercicioPendiente.id_ejercicio);
            PlayerPrefs.Save();

            OcultarTodosLosPanelesExtras();
            if (panelJuegoOraciones != null) panelJuegoOraciones.SetActive(true);

            if (controladorJuegoOracion != null)
            {
                controladorJuegoOracion.CargarEjercicioActual();
            }

            Debug.Log($"Iniciando oración ID: {ejercicioPendiente.id_ejercicio} con dificultad unificada {dificultadActual}");
        }
        else
        {
            Debug.LogWarning("¡No hay más oraciones pendientes para esta dificultad!");
        }
    }

    public void VolverDesdeMinijuegoOraciones()
    {
        if (panelJuegoOraciones != null) panelJuegoOraciones.SetActive(false);

        if (carruselJuego != null) carruselJuego.DetenerJuego();
        GestorAudioJuego.Instance?.ReproducirTap();
        VolverAlMenu();
    }

    // ==========================================
    // UTILIDADES GENERALES DE PANELES
    // ==========================================
    private void OcultarTodosLosPanelesExtras()
    {
        foreach (var panel in panelesSecciones)
        {
            if (panel != null) panel.gameObject.SetActive(false);
        }

        if (panelJuego != null) panelJuego.SetActive(false);
        if (panelJuegoOraciones != null) panelJuegoOraciones.SetActive(false);
        if (panelPregunta != null) panelPregunta.SetActive(false);
        if (panelMusica != null) panelMusica.SetActive(false);
    }

    public void VolverAlMenu()
    {
        if (carruselJuego != null) carruselJuego.DetenerJuego();
        if (carruselMusica != null) carruselMusica.DetenerCarruselMusica();

        GestorAudioJuego.Instance?.ReproducirTap();
        OcultarTodosLosPanelesExtras();
        ActualizarTodasLasBarrasProgreso();


        int destino = Mathf.Clamp(ultimoPanelSeccionIndice, 0, panelesSecciones.Length - 1);
        indiceActual = destino;

        for (int i = 0; i < panelesSecciones.Length; i++)
        {
            if (panelesSecciones[i] == null) continue;
            bool esDestino = (i == destino);
            panelesSecciones[i].gameObject.SetActive(esDestino);
            Vector2 pos = panelesSecciones[i].anchoredPosition;
            pos.x = esDestino ? 0f : (i < destino ? -anchoPantalla : anchoPantalla);
            panelesSecciones[i].anchoredPosition = pos;
        }

        ActualizarEscalaBotonesInstantanea(destino);
        Debug.Log("Regresando al último panel de sección visitado: " + destino);

        Resources.UnloadUnusedAssets();

    }

    public void MostrarMenuPrincipal()
    {
        VolverAlMenu();
        GestorAudioJuego.Instance?.ReproducirTap();

    }
}