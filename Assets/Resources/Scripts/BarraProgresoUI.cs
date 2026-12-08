using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BarraProgresoUI : MonoBehaviour
{
    [Header("Elementos visuales")]
    public TMP_Text textoConteo;     // Ej: "1/5"
    public Slider barraSlider;       // Opcional: si usas un UI Slider (0 a 1)
    public Image barraRelleno;       // Opcional: si usas Image con Fill Method = Horizontal

    public void ActualizarProgreso(int completados, int total)
    {
        if (total <= 0)
        {
            if (textoConteo != null) textoConteo.text = "0/0";
            SetValorBarra(0f);
            return;
        }

        int segurosCompletados = Mathf.Clamp(completados, 0, total);
        float ratio = (float)segurosCompletados / total;

        if (textoConteo != null)
            textoConteo.text = $"{segurosCompletados}/{total}";

        SetValorBarra(ratio);
    }

    private void SetValorBarra(float valor)
    {
        if (barraSlider != null)
        {
            barraSlider.minValue = 0f;
            barraSlider.maxValue = 1f;
            barraSlider.value = valor;
        }

        if (barraRelleno != null)
        {
            barraRelleno.fillAmount = valor;
        }
    }
}