using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CarruselCartasController : MonoBehaviour
{
    [Header("Referencias UI")]
    public ScrollRect scrollRect;
    public RectTransform viewport;
    public RectTransform content;

    [Header("Tamaño y Separación")]
    [Range(0.4f, 1.8f)]
    public float tamanoCarta = 0.90f;         // Escala proporcional de las cartas respecto al alto del Viewport
    public float espacioEntreCartas = 28f;    // Separación libre entre cada carta (en píxeles)
    public bool permitirCentrarExtremos = true; // Permite que la 1ª y última carta lleguen al centro

    [Header("Efecto al pasar por el Centro")]
    public float elevacionCentralY = 22f;     // Cuántos píxeles sube la carta al llegar al centro
    public float zoomExtraCentro = 1.06f;     // Ligero aumento al estar en el centro (1.0 = sin zoom extra)
    public float opacidadLateral = 0.85f;     // Opacidad de las cartas fuera del centro (1.0 = todas iguales)

    private List<RectTransform> cartas = new List<RectTransform>();
    private List<CanvasGroup> canvasGroups = new List<CanvasGroup>();
    private float anchoOriginal = 220f;
    private float altoOriginal = 310f;
    private float escalaBase = 1f;
    private float anchoVisualCarta;
    private float inicioX;

    private float ultimoTamano;
    private float ultimoEspacio;

    public void InicializarCarrusel()
    {
        if (scrollRect == null) scrollRect = GetComponent<ScrollRect>();
        if (viewport == null && scrollRect != null) viewport = scrollRect.viewport;
        if (content == null && scrollRect != null) content = scrollRect.content;
        if (content == null || viewport == null || scrollRect == null) return;

        // Deslizamiento horizontal libre con inercia nativa de Unity
        scrollRect.horizontal = true;
        scrollRect.vertical = false;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;

        // Área transparente en Viewport para poder deslizar tocando también los espacios entre cartas
        Image imgViewport = viewport.GetComponent<Image>();
        if (imgViewport == null) imgViewport = viewport.gameObject.AddComponent<Image>();
        imgViewport.color = new Color(0f, 0f, 0f, 0f);
        imgViewport.raycastTarget = true;

        // Desactivar LayoutGroups en Content para que no interfieran
        HorizontalLayoutGroup hlg = content.GetComponent<HorizontalLayoutGroup>();
        if (hlg != null) hlg.enabled = false;
        ContentSizeFitter csf = content.GetComponent<ContentSizeFitter>();
        if (csf != null) csf.enabled = false;

        cartas.Clear();
        canvasGroups.Clear();

        foreach (Transform child in content)
        {
            RectTransform rect = child as RectTransform;
            if (rect == null) continue;

            if (rect.sizeDelta.x > 10f) anchoOriginal = rect.sizeDelta.x;
            else if (rect.rect.width > 10f) anchoOriginal = rect.rect.width;

            if (rect.sizeDelta.y > 10f) altoOriginal = rect.sizeDelta.y;
            else if (rect.rect.height > 10f) altoOriginal = rect.rect.height;

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            CanvasGroup cg = child.GetComponent<CanvasGroup>();
            if (cg == null) cg = child.gameObject.AddComponent<CanvasGroup>();

            cartas.Add(rect);
            canvasGroups.Add(cg);
        }

        if (cartas.Count == 0) return;

        content.anchorMin = new Vector2(0f, 0.5f);
        content.anchorMax = new Vector2(0f, 0.5f);
        content.pivot = new Vector2(0f, 0.5f);

        RecalcularLayout();

        // Empezar al inicio del recorrido
        content.anchoredPosition = Vector2.zero;
        scrollRect.velocity = Vector2.zero;
        ActualizarElevacionCentro();
    }

    private void RecalcularLayout()
    {
        ultimoTamano = tamanoCarta;
        ultimoEspacio = espacioEntreCartas;

        float anchoViewport = viewport.rect.width;
        float altoViewport = viewport.rect.height;
        if (anchoViewport <= 0f || altoViewport <= 0f) return;

        // Calcular escala base según la altura disponible (dejando margen superior para la elevación)
        float altoDisponible = altoViewport - elevacionCentralY - 14f;
        escalaBase = Mathf.Clamp((altoDisponible / altoOriginal) * tamanoCarta, 0.05f, 3f);

        // Ancho real que ocupa cada carta ya escalada
        anchoVisualCarta = anchoOriginal * escalaBase;

        // Margen lateral dinámico para que la primera y última carta puedan llegar al centro
        float margenLateral = permitirCentrarExtremos
            ? Mathf.Max(20f, (anchoViewport - anchoVisualCarta) * 0.5f)
            : 20f;

        // El ancho total de Content crece dinámicamente según cuántas cartas haya
        float anchoCartasYEspacios = (cartas.Count * anchoVisualCarta) + (Mathf.Max(0, cartas.Count - 1) * espacioEntreCartas);
        float anchoTotalContent = (margenLateral * 2f) + anchoCartasYEspacios;

        content.sizeDelta = new Vector2(Mathf.Max(anchoViewport, anchoTotalContent), altoViewport);
        inicioX = margenLateral + (anchoVisualCarta * 0.5f);
    }

    void Update()
    {
        if (content != null && content.childCount != cartas.Count)
        {
            InicializarCarrusel();
            return;
        }

        // Actualiza en vivo si modificas Tamano Carta o Espacio Entre Cartas en el Inspector
        if (cartas.Count > 0 && (!Mathf.Approximately(ultimoTamano, tamanoCarta) || !Mathf.Approximately(ultimoEspacio, espacioEntreCartas)))
        {
            RecalcularLayout();
        }
    }

    void LateUpdate()
    {
        if (cartas.Count > 0)
        {
            ActualizarElevacionCentro();
        }
    }

    private void ActualizarElevacionCentro()
    {
        Vector3 centroViewport = viewport.TransformPoint(viewport.rect.center);
        float radioInfluencia = anchoVisualCarta + espacioEntreCartas;

        for (int i = 0; i < cartas.Count; i++)
        {
            if (cartas[i] == null) continue;

            // Posición X fija respetando el espacio exacto entre cartas
            float posX = inicioX + i * (anchoVisualCarta + espacioEntreCartas);

            // Distancia de esta carta respecto al centro del Viewport
            Vector3 centroCarta = cartas[i].TransformPoint(cartas[i].rect.center);
            float distanciaAlCentro = Mathf.Abs(centroViewport.x - centroCarta.x);

            // t = 1 justo en el centro, t = 0 cuando sale del centro
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - (distanciaAlCentro / radioInfluencia)));

            // Elevar suavemente en Y solo al pasar por el centro
            float posY = Mathf.Lerp(0f, elevacionCentralY, t);
            cartas[i].anchoredPosition = new Vector2(posX, posY);

            // Escala uniforme (sin deformar el diseño de la carta)
            float escalaActual = escalaBase * Mathf.Lerp(1f, zoomExtraCentro, t);
            cartas[i].localScale = new Vector3(escalaActual, escalaActual, 1f);

            if (canvasGroups[i] != null)
            {
                canvasGroups[i].alpha = Mathf.Lerp(opacidadLateral, 1f, t);
            }
        }
    }
}