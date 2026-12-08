using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CarruselConMoldes : MonoBehaviour
{
    [Header("Tus 3 Moldes Visuales (Posición y Tamaño)")]
    public RectTransform moldeIzquierda;
    public RectTransform moldeCentro;
    public RectTransform moldeDerecha;

    [Header("Contenedor y Botones")]
    public RectTransform contenedorCartas; // Aquí instancia las cartas ControladorJuegoOracion
    public Button botonIzquierda;
    public Button botonDerecha;

    [Header("Ajustes Visuales y Animación")]
    public float opacidadLateral = 0.70f;
    public float duracionAnimacion = 0.30f;
    public bool ocultarMoldesAlJugar = true;
    public bool bloquearBotonesEnExtremos = true;

    private struct EstadoMolde
    {
        public Vector2 posicion;
        public float escala;
        public float alpha;
    }

    private List<RectTransform> cartas = new List<RectTransform>();
    private List<CanvasGroup> canvasGroups = new List<CanvasGroup>();
    private float anchoNativoPrefab = 220f;
    private float altoNativoPrefab = 310f;

    private int indiceCentral = 1;
    private bool animando = false;

    void Start()
    {
        if (ocultarMoldesAlJugar)
        {
            OcultarVisualMolde(moldeIzquierda);
            OcultarVisualMolde(moldeCentro);
            OcultarVisualMolde(moldeDerecha);
        }

        if (botonIzquierda != null) botonIzquierda.onClick.AddListener(MoverHaciaIzquierda);
        if (botonDerecha != null) botonDerecha.onClick.AddListener(MoverHaciaDerecha);
    }

    private void OcultarVisualMolde(RectTransform molde)
    {
        if (molde == null) return;
        Image img = molde.GetComponent<Image>();
        if (img != null) img.enabled = false;
    }

    void Update()
    {
        if (contenedorCartas == null) return;

        // Detecta automáticamente cuando ControladorJuegoOracion carga nuevas cartas
        if (!animando && HuboCambioEnCartas())
        {
            InicializarCartas();
        }
    }

    private bool HuboCambioEnCartas()
    {
        if (contenedorCartas.childCount != cartas.Count) return true;
        for (int i = 0; i < cartas.Count; i++)
        {
            if (cartas[i] == null) return true;
        }
        return false;
    }

    public void InicializarCartas()
    {
        StopAllCoroutines();
        animando = false;
        cartas.Clear();
        canvasGroups.Clear();

        if (contenedorCartas == null || moldeCentro == null || moldeIzquierda == null || moldeDerecha == null)
            return;

        contenedorCartas.pivot = new Vector2(0.5f, 0.5f);

        foreach (Transform child in contenedorCartas)
        {
            RectTransform rect = child as RectTransform;
            if (rect == null) continue;

            // Leer tamaño original del prefab para calcular la reducción proporcional
            if (rect.sizeDelta.x > 10f) anchoNativoPrefab = rect.sizeDelta.x;
            else if (rect.rect.width > 10f) anchoNativoPrefab = rect.rect.width;

            if (rect.sizeDelta.y > 10f) altoNativoPrefab = rect.sizeDelta.y;
            else if (rect.rect.height > 10f) altoNativoPrefab = rect.rect.height;

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            CanvasGroup cg = child.GetComponent<CanvasGroup>();
            if (cg == null) cg = child.gameObject.AddComponent<CanvasGroup>();

            cartas.Add(rect);
            canvasGroups.Add(cg);
        }

        if (cartas.Count == 0)
        {
            ActualizarEstadoBotones();
            return;
        }

        indiceCentral = cartas.Count >= 3 ? 1 : 0;
        AplicarEstadosInstantaneos();
    }

    private EstadoMolde LeerEstadoDesdeMolde(RectTransform molde, float alpha)
    {
        // Convierte la posición visual del molde al espacio local de contenedorCartas
        Vector3 mundoCentroMolde = molde.TransformPoint(molde.rect.center);
        Vector2 posLocal = contenedorCartas.InverseTransformPoint(mundoCentroMolde);

        // Calcula la escala uniforme necesaria para que el prefab mida exactamente lo mismo que el molde
        float anchoVisualMolde = molde.rect.width * Mathf.Abs(molde.localScale.x);
        float altoVisualMolde = molde.rect.height * Mathf.Abs(molde.localScale.y);

        float escalaX = anchoVisualMolde / anchoNativoPrefab;
        float escalaY = altoVisualMolde / altoNativoPrefab;
        float escalaUniforme = Mathf.Min(escalaX, escalaY);

        return new EstadoMolde
        {
            posicion = posLocal,
            escala = escalaUniforme,
            alpha = alpha
        };
    }

    private EstadoMolde ObtenerEstadoPorOffset(int offset)
    {
        EstadoMolde estIzq = LeerEstadoDesdeMolde(moldeIzquierda, opacidadLateral);
        EstadoMolde estCen = LeerEstadoDesdeMolde(moldeCentro, 1f);
        EstadoMolde estDer = LeerEstadoDesdeMolde(moldeDerecha, opacidadLateral);

        if (offset == -1) return estIzq;
        if (offset == 0) return estCen;
        if (offset == 1) return estDer;

        // Posición de entrada/salida fuera de la izquierda
        if (offset <= -2)
        {
            Vector2 pasoIzq = estIzq.posicion - estCen.posicion;
            return new EstadoMolde
            {
                posicion = estIzq.posicion + (pasoIzq * 0.85f),
                escala = estIzq.escala * 0.85f,
                alpha = 0f
            };
        }

        // Posición de entrada/salida fuera de la derecha
        Vector2 pasoDer = estDer.posicion - estCen.posicion;
        return new EstadoMolde
        {
            posicion = estDer.posicion + (pasoDer * 0.85f),
            escala = estDer.escala * 0.85f,
            alpha = 0f
        };
    }

    private void AplicarEstadosInstantaneos()
    {
        for (int i = 0; i < cartas.Count; i++)
        {
            int offset = i - indiceCentral;
            bool visible = Mathf.Abs(offset) <= 1;

            cartas[i].gameObject.SetActive(visible);
            if (!visible) continue;

            EstadoMolde estado = ObtenerEstadoPorOffset(offset);
            cartas[i].anchoredPosition = estado.posicion;
            cartas[i].localScale = new Vector3(estado.escala, estado.escala, 1f);
            canvasGroups[i].alpha = estado.alpha;
        }

        if (indiceCentral >= 0 && indiceCentral < cartas.Count)
        {
            cartas[indiceCentral].SetAsLastSibling();
        }

        ActualizarEstadoBotones();
    }

    public void MoverHaciaDerecha()
    {
        if (animando || cartas.Count <= 1) return;
        int siguiente = indiceCentral + 1;
        if (siguiente >= cartas.Count) return;

        StartCoroutine(AnimarTransicion(siguiente));
    }

    public void MoverHaciaIzquierda()
    {
        if (animando || cartas.Count <= 1) return;
        int anterior = indiceCentral - 1;
        if (anterior < 0) return;

        StartCoroutine(AnimarTransicion(anterior));
    }

    private IEnumerator AnimarTransicion(int nuevoIndiceCentral)
    {
        animando = true;
        int total = cartas.Count;

        EstadoMolde[] inicio = new EstadoMolde[total];
        EstadoMolde[] destino = new EstadoMolde[total];
        bool[] participa = new bool[total];

        for (int i = 0; i < total; i++)
        {
            int offsetInicio = i - indiceCentral;
            int offsetDestino = i - nuevoIndiceCentral;

            if (Mathf.Abs(offsetInicio) <= 1 || Mathf.Abs(offsetDestino) <= 1)
            {
                participa[i] = true;
                cartas[i].gameObject.SetActive(true);
                inicio[i] = ObtenerEstadoPorOffset(offsetInicio);
                destino[i] = ObtenerEstadoPorOffset(offsetDestino);
            }
        }

        float tiempo = 0f;
        bool ordenCapaActualizado = false;

        while (tiempo < duracionAnimacion)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tiempo / duracionAnimacion));

            if (!ordenCapaActualizado && t >= 0.5f)
            {
                ordenCapaActualizado = true;
                cartas[nuevoIndiceCentral].SetAsLastSibling();
            }

            for (int i = 0; i < total; i++)
            {
                if (!participa[i]) continue;

                cartas[i].anchoredPosition = Vector2.Lerp(inicio[i].posicion, destino[i].posicion, t);

                float esc = Mathf.Lerp(inicio[i].escala, destino[i].escala, t);
                cartas[i].localScale = new Vector3(esc, esc, 1f);

                canvasGroups[i].alpha = Mathf.Lerp(inicio[i].alpha, destino[i].alpha, t);
            }

            yield return null;
        }

        indiceCentral = nuevoIndiceCentral;
        AplicarEstadosInstantaneos();
        animando = false;
    }

    private void ActualizarEstadoBotones()
    {
        if (!bloquearBotonesEnExtremos) return;

        if (botonIzquierda != null)
            botonIzquierda.interactable = cartas.Count > 1 && indiceCentral > 0;

        if (botonDerecha != null)
            botonDerecha.interactable = cartas.Count > 1 && indiceCentral < cartas.Count - 1;
    }
}