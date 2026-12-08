using UnityEngine;
using System.Collections.Generic;

public class ControladorColeccion : MonoBehaviour
{
    [Header("Referencias de UI")]
    public Transform contentContainer; // Arrastra aquí el objeto 'Content' del Scroll View
    public GameObject cartaPrefab;     // Arrastra aquí tu Prefab de carta

    [Header("Datos de Sesión (Ejemplo)")]
    public int idUsuarioActual = 1;    // Cambia esto por el ID del usuario que haya iniciado sesión en tu juego

    void Start()
    {
        CargarColeccionDelUsuario();
    }

    public void CargarColeccionDelUsuario()
    {
        // 1. Validar que el DatabaseManager exista
        if (GameDatabaseManager.Instance == null || GameDatabaseManager.Instance.Connection == null)
        {
            Debug.LogError("GameDatabaseManager no está inicializado aún.");
            return;
        }

        // 2. Limpiar el contenedor por si se recarga la vista
        foreach (Transform hijo in contentContainer)
        {
            Destroy(hijo.gameObject);
        }

        // 3. Obtener las cartas del usuario usando el método de tu GameDatabaseManager
        List<Carta> cartasDelUsuario = GameDatabaseManager.Instance.ObtenerCartasDeUsuario(idUsuarioActual);

        Debug.Log($"Cartas encontradas para el usuario {idUsuarioActual}: {cartasDelUsuario.Count}");

        // 4. Instanciar cada carta en el Grid Layout Group
        foreach (Carta cartaData in cartasDelUsuario)
        {
            GameObject nuevaCartaGO = Instantiate(cartaPrefab, contentContainer);

            // Configurar los datos visuales de la carta
            CartaUI cartaUI = nuevaCartaGO.GetComponent<CartaUI>();
            if (cartaUI != null)
            {
                // Cargamos la imagen desde la carpeta Resources (ej: Resources/Cartas/Dance)
                // Asegúrate de que tus imágenes en Resources/Cartas/ se llamen igual que la propiedad 'palabra'
                Sprite spriteIlustracion = Resources.Load<Sprite>("CartasCanva/" + cartaData.palabra);

                if (spriteIlustracion == null)
                {
                    // Sprite por defecto si la imagen no existe en Resources
                    spriteIlustracion = Resources.Load<Sprite>("Cartas/Default");
                }

                cartaUI.ConfigurarCarta(cartaData, spriteIlustracion);
            }
        }
    }
}