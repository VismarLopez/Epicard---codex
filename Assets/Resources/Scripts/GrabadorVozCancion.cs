using System;
using System.Collections;
using System.IO;
using UnityEngine;
#if PLATFORM_ANDROID
using UnityEngine.Android;
#endif

public class GrabadorVozCancion : MonoBehaviour
{
    [Header("Configuración de Captura")]
    public int sampleRate = 16000;
    public int maxDuracionSegundos = 300;
    [Tooltip("Nivel RMS mínimo para considerar que existe audio útil.")]
    public float umbralEnergiaMinima = 0.0005f;

    public bool EstaGrabando { get; private set; }
    public string DispositivoActual { get; private set; }

    private AudioClip _bufferCaptura;

    public IEnumerator AsegurarPermisosYDispositivo(Action<bool, string> onListo)
    {
#if PLATFORM_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            Permission.RequestUserPermission(Permission.Microphone);
            float espera = 0f;
            while (!Permission.HasUserAuthorizedPermission(Permission.Microphone) && espera < 10f)
            {
                espera += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            onListo?.Invoke(false, "Permiso de micrófono denegado.");
            yield break;
        }
#endif
        if (Microphone.devices == null || Microphone.devices.Length == 0)
        {
            onListo?.Invoke(false, "No se detectó ningún micrófono.");
            yield break;
        }

        DispositivoActual = Microphone.devices[0];
        onListo?.Invoke(true, null);
    }

    public bool IniciarGrabacionContinua()
    {
        CancelarGrabacion();

        if (string.IsNullOrEmpty(DispositivoActual))
        {
            if (Microphone.devices == null || Microphone.devices.Length == 0) return false;
            DispositivoActual = Microphone.devices[0];
        }

        _bufferCaptura = Microphone.Start(DispositivoActual, loop: false, lengthSec: maxDuracionSegundos, frequency: sampleRate);
        EstaGrabando = _bufferCaptura != null;
        return EstaGrabando;
    }

    public AudioClip DetenerYExtraerGrabacion(out bool valida, out string motivo)
    {
        valida = false;
        motivo = null;

        if (_bufferCaptura == null)
        {
            EstaGrabando = false;
            motivo = "No existe buffer de grabación.";
            return null;
        }

        int muestras = Microphone.IsRecording(DispositivoActual)
            ? Microphone.GetPosition(DispositivoActual)
            : _bufferCaptura.samples;

        if (!string.IsNullOrEmpty(DispositivoActual) && Microphone.IsRecording(DispositivoActual))
        {
            Microphone.End(DispositivoActual);
        }
        EstaGrabando = false;

        if (muestras <= 0)
        {
            motivo = "La grabación está vacía.";
            LiberarClip(ref _bufferCaptura);
            return null;
        }

        int canales = _bufferCaptura.channels;
        float[] datos = new float[muestras * canales];
        _bufferCaptura.GetData(datos, 0);
        LiberarClip(ref _bufferCaptura);

        double sumaCuadrados = 0.0;
        for (int i = 0; i < datos.Length; i++)
        {
            sumaCuadrados += datos[i] * datos[i];
        }
        double rms = Math.Sqrt(sumaCuadrados / Math.Max(1, datos.Length));

        if (rms < umbralEnergiaMinima)
        {
            motivo = "Grabación silenciosa o con nivel insuficiente.";
            return null;
        }

        AudioClip clipFinal = AudioClip.Create("GrabacionCantoContinua", muestras, canales, sampleRate, false);
        clipFinal.SetData(datos, 0);
        valida = true;
        return clipFinal;
    }

    /// <summary>
    /// Convierte un segmento de AudioClip (o todo el clip) a WAV PCM 16-bit mono.
    /// </summary>
    public static byte[] ConvertirSegmentoAWavPcm16(AudioClip clip, float inicioSegundos, float finSegundos)
    {
        if (clip == null) return Array.Empty<byte>();

        int sampleRateClip = clip.frequency;
        int canales = clip.channels;
        int totalSamples = clip.samples;

        int startSample = Mathf.Clamp(Mathf.FloorToInt(inicioSegundos * sampleRateClip), 0, totalSamples);
        int endSample = Mathf.Clamp(Mathf.CeilToInt(finSegundos * sampleRateClip), startSample, totalSamples);
        int lengthSamples = endSample - startSample;
        if (lengthSamples <= 0) return Array.Empty<byte>();

        float[] rawData = new float[lengthSamples * canales];
        clip.GetData(rawData, startSample);

        // Mezclar a mono si tiene más de 1 canal
        short[] pcm16 = new short[lengthSamples];
        for (int i = 0; i < lengthSamples; i++)
        {
            float sumaCanales = 0f;
            for (int c = 0; c < canales; c++)
            {
                sumaCanales += rawData[i * canales + c];
            }
            float monoSample = Mathf.Clamp(sumaCanales / canales, -1f, 1f);
            pcm16[i] = (short)(monoSample < 0 ? monoSample * short.MinValue : monoSample * short.MaxValue);
        }

        using (var stream = new MemoryStream())
        using (var writer = new BinaryWriter(stream))
        {
            int byteRate = sampleRateClip * 1 * 2; // 1 canal * 16 bits
            int dataSize = pcm16.Length * 2;

            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataSize);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16); // Subchunk1Size para PCM
            writer.Write((short)1); // AudioFormat = 1 (PCM)
            writer.Write((short)1); // NumChannels = 1 (Mono)
            writer.Write(sampleRateClip);
            writer.Write(byteRate);
            writer.Write((short)2); // BlockAlign
            writer.Write((short)16); // BitsPerSample
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);

            for (int i = 0; i < pcm16.Length; i++)
            {
                writer.Write(pcm16[i]);
            }

            writer.Flush();
            return stream.ToArray();
        }
    }

    public void CancelarGrabacion()
    {
        if (!string.IsNullOrEmpty(DispositivoActual) && Microphone.IsRecording(DispositivoActual))
        {
            Microphone.End(DispositivoActual);
        }
        EstaGrabando = false;
        LiberarClip(ref _bufferCaptura);
    }

    public static void LiberarClip(ref AudioClip clip)
    {
        if (clip != null)
        {
            Destroy(clip);
            clip = null;
        }
    }

    private void OnDestroy()
    {
        CancelarGrabacion();
    }
}