using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class GestorAudioJuego : MonoBehaviour
{
    public static GestorAudioJuego Instance { get; private set; }

    [Header("Clips de Audio")]
    public AudioClip sonidoCorrecto;
    public AudioClip sonidoIncorrecto;
    public AudioClip sonidoTap;

    [Header("Ajustes")]
    [Range(0f, 1f)]
    public float volumenGeneral = 1f;

    [Tooltip("Variación ligera de pitch en el sonido de tap para que se sienta más natural.")]
    [Range(0f, 0.25f)]
    public float variacionPitchTap = 0.06f;

    public bool silenciado { get; private set; }

    private AudioSource audioSource;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
    }

    public void ReproducirCorrecto()
    {
        ReproducirClip(sonidoCorrecto, 1f);
    }

    public void ReproducirIncorrecto()
    {
        ReproducirClip(sonidoIncorrecto, 1f);
    }

    public void ReproducirTap()
    {
        float pitch = 1f;
        if (variacionPitchTap > 0f)
        {
            pitch = 1f + Random.Range(-variacionPitchTap, variacionPitchTap);
        }

        ReproducirClip(sonidoTap, pitch);
    }

    public void ReproducirClip(AudioClip clip, float pitch = 1f)
    {
        if (silenciado || clip == null || audioSource == null) return;

        audioSource.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
        audioSource.PlayOneShot(clip, volumenGeneral);
    }

    public void EstablecerSilencio(bool estado)
    {
        silenciado = estado;
    }
}