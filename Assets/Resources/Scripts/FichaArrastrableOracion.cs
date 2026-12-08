using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(CanvasGroup))]
public class FichaArrastrableOracion : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    [Header("Referencias Visuales (Estilo Duolingo)")]
    public Image huecoGris;
    public RectTransform visualFicha;

    public FichaOracion Datos { get; private set; }
    public bool EstaEnRespuesta { get; set; }

    private ControladorJuegoOracion controlador;
    private RectTransform rt;
    private CanvasGroup canvasGroup;
    private Canvas canvas;

    private int indicePrevio;
    private bool fueArrastrada;
    private Vector2 posicionInicialPuntero;

    public void Inicializar(FichaOracion datos, ControladorJuegoOracion ctrl, Canvas rootCanvas)
    {
        Datos = datos;
        controlador = ctrl;
        canvas = rootCanvas;
        rt = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();

        if (visualFicha == null)
            visualFicha = rt;

        var tmp = visualFicha.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null && datos != null)
        {
            tmp.text = datos.texto_ficha;
        }
        AjustarAnchoFichaAlTexto(tmp);
        EstaEnRespuesta = false;
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
        SetEstadoHuecoGris(false);
    }

    public void SetEstadoHuecoGris(bool mostrarHueco)
    {
        if (huecoGris != null)
            huecoGris.gameObject.SetActive(mostrarHueco);

        if (visualFicha != null && visualFicha != rt)
            visualFicha.gameObject.SetActive(!mostrarHueco);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (controlador == null || controlador.capaArrastre == null) return;

        fueArrastrada = true;
        posicionInicialPuntero = eventData.position;
        indicePrevio = transform.GetSiblingIndex();

        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.95f;

        controlador.capaArrastre.SetAsLastSibling();
        transform.SetParent(controlador.capaArrastre, false);
        transform.SetAsLastSibling();
        rt.localScale = Vector3.one;

        SeguirPuntero(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (controlador == null || controlador.capaArrastre == null) return;

        SeguirPuntero(eventData);

        if (controlador.EstaSobreRespuesta(eventData))
        {
            controlador.ActualizarPrevisualizacionInsercion(rt, eventData);
        }
        else
        {
            controlador.OcultarEspaciador();
        }
    }

    private void SeguirPuntero(PointerEventData eventData)
    {
        Camera cam = ObtenerCamaraCanvas(eventData);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            controlador.capaArrastre, eventData.position, cam, out Vector2 puntoLocal))
        {
            rt.anchoredPosition = puntoLocal;
        }
    }

    private Camera ObtenerCamaraCanvas(PointerEventData eventData)
    {
        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();

        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        return canvas.worldCamera != null ? canvas.worldCamera : eventData.pressEventCamera;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;

        if (controlador == null)
        {
            fueArrastrada = false;
            return;
        }

        if (controlador.EstaSobreRespuesta(eventData))
        {
            int idx = controlador.ObtenerIndiceEspaciadorYLimpiar();
            controlador.FijarFichaEnIndice(this, idx);
        }
        else
        {
            controlador.OcultarEspaciador();

            if (controlador.EstaSobreDisponibles(eventData))
            {
                controlador.SoltarEnDisponibles(this);
            }
            else if (EstaEnRespuesta)
            {
                controlador.FijarFichaEnIndice(this, Mathf.Clamp(indicePrevio, 0, controlador.contenedorRespuesta.childCount));
            }
            else
            {
                controlador.SoltarEnDisponibles(this);
            }
        }

        fueArrastrada = false;
    }
    private void AjustarAnchoFichaAlTexto(TMP_Text tmp, float paddingHorizontal = 36f)
    {
        if (tmp == null || rt == null) return;

        tmp.ForceMeshUpdate();
        float anchoTexto = tmp.preferredWidth;
        float anchoMinimo = 110f;
        float anchoFinal = Mathf.Max(anchoMinimo, anchoTexto + paddingHorizontal);

        rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, anchoFinal);

        var le = GetComponent<LayoutElement>();
        if (le != null)
        {
            le.preferredWidth = anchoFinal;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (fueArrastrada || controlador == null) return;
        if (Vector2.Distance(posicionInicialPuntero, eventData.position) > 12f) return;

        if (!EstaEnRespuesta)
            controlador.EnviarFichaARespuesta(this);
        else
            controlador.SoltarEnDisponibles(this);
    }
}