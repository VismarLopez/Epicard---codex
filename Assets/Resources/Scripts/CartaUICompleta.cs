using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CartaUICompleta : MonoBehaviour
{
    [Header("Parte Superior (Header)")]
    public TextMeshProUGUI txtNombre;      // Referencia a 'nombre'
    public TextMeshProUGUI txtPronun;      // Referencia a 'pronun'
    public TextMeshProUGUI txtNumero;      // Referencia a 'numero' (opcional)

    [Header("Área de Imagen / Marco")]
    public Image imgIlustracion;           // Referencia a 'Image' (dentro de marcoBlanco) para el dibujo animado

    [Header("Parte Baja (Footer / Significado)")]
    public TextMeshProUGUI txtSignificado; // Referencia a 'Contenido' (dentro de PanelDescripcion)
    public Button btnSonido;               // Referencia al componente Button en 'ButtonSonido'

    [Header("Audio")]
    public AudioSource audioSource;        // Opcional: si se deja vacío, se busca o agrega en la carta

    private string palabraParaAudio;
    private string categoriaParaAudio;

    void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    /// <summary>
    /// Configura todos los datos de la carta con la nueva estructura jerárquica.
    /// </summary>
    public void ConfigurarCartaCompleta(
        Carta cartaDatos,
        Sprite spriteIlustracion,
        string numeroCarta = "",
        string palabraRealAudio = null,
        string nombreCategoria = null)
    {
        if (cartaDatos == null) return;

        // 1. Asignar Nombre / Palabra (puede ir enmascarada con "???" si el juego lo requiere)
        if (txtNombre != null)
        {
            txtNombre.text = cartaDatos.palabra;
        }

        // 2. Asignar Pronunciación / Subtítulo (ej: "/dæns/")
        if (txtPronun != null)
        {
            txtPronun.text = cartaDatos.subtitulo;
        }

        // 3. Asignar Número de carta (si lo usas)
        if (txtNumero != null)
        {
            txtNumero.text = string.IsNullOrEmpty(numeroCarta) ? cartaDatos.id_carta.ToString() : numeroCarta;
        }

        // 4. Asignar la Ilustración (Dibujo animado) al componente Image interior
        if (imgIlustracion != null && spriteIlustracion != null)
        {
            imgIlustracion.gameObject.SetActive(true);
            imgIlustracion.sprite = spriteIlustracion;
            imgIlustracion.preserveAspect = true;
        }

        // 5. Asignar el Significado o Descripción en el panel inferior
        if (txtSignificado != null)
        {
            txtSignificado.text = cartaDatos.significado;
        }

        // Guardar palabra real y categoría para reproducir el audio correcto
        palabraParaAudio = !string.IsNullOrWhiteSpace(palabraRealAudio)
            ? palabraRealAudio.Trim().ToLower()
            : (cartaDatos.palabra != null ? cartaDatos.palabra.Trim().ToLower() : "");

        categoriaParaAudio = !string.IsNullOrWhiteSpace(nombreCategoria)
            ? nombreCategoria.Trim().ToLower()
            : "";

        // 6. Configurar la acción del botón de sonido
        if (btnSonido != null)
        {
            btnSonido.onClick.RemoveAllListeners();
            btnSonido.onClick.AddListener(ReproducirSonidoCarta);
        }
    }

    private void ReproducirSonidoCarta()
    {
        if (string.IsNullOrWhiteSpace(palabraParaAudio) || palabraParaAudio.Contains("?"))
        {
            Debug.LogWarning("No hay palabra válida configurada para reproducir audio en esta carta.");
            return;
        }

        AudioClip clip = null;

        if (!string.IsNullOrWhiteSpace(categoriaParaAudio))
        {
            clip = Resources.Load<AudioClip>($"audio/{categoriaParaAudio}/{palabraParaAudio}");
        }

        if (clip == null)
        {
            clip = Resources.Load<AudioClip>($"audio/{palabraParaAudio}");
        }

        if (clip == null)
        {
            Debug.LogWarning($"No se encontró AudioClip para '{palabraParaAudio}' en Resources/audio/.");
            return;
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        audioSource.Stop();
        audioSource.clip = clip;
        audioSource.Play();
    }
}