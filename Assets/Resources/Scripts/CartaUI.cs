using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CartaUI : MonoBehaviour
{
    [Header("Referencias de UI")]
    public TextMeshProUGUI txtNombre;     // Arrastra aquí el texto de la palabra
    public TextMeshProUGUI txtIdNumero;   // Arrastra aquí el texto para el ID (ej: "#1")

    [Header("Referencias Visuales")]
    public Image imgIlustracion;          // Arrastra aquí la imagen de la carta

    // Método que recibe los datos de SQLite y los pinta en la carta
    public void ConfigurarCarta(Carta datosCarta, Sprite spriteIlustracion)
    {
        // 1. Pintar la palabra de la carta
        if (txtNombre != null)
        {
            txtNombre.text = datosCarta.palabra;
        }

        // 2. Pintar el ID numérico de la carta (convertido a texto con un formato opcional)
        if (txtIdNumero != null)
        {
            txtIdNumero.text = "#" + datosCarta.id_carta.ToString();
        }

        // 3. Asignar la imagen y cuidar que no se deforme
        if (imgIlustracion != null && spriteIlustracion != null)
        {
            imgIlustracion.sprite = spriteIlustracion;
            imgIlustracion.preserveAspect = true;
        }
    }
}