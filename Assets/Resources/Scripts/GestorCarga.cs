using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using System.IO;

public class GestorCarga : MonoBehaviour
{
    [Header("Referencias UI")]
    public Image barra;

    private bool terminado = false;

    void Start()
    {
        // 1. ASEGURAR QUE EL GAME DATABASE MANAGER EXISTA Y SEA PERSISTENTE
        AsegurarGestorBaseDeDatos();

        // 2. Iniciar la animación de la barra de carga
        StartCoroutine(CargaRealista());
    }

    private void AsegurarGestorBaseDeDatos()
    {
        // Verificamos si ya existe una instancia en memoria
        if (GameDatabaseManager.Instance == null)
        {
            // Si no existe, creamos un GameObject invisible en la escena de carga con el script de la BD
            GameObject dbManagerObj = new GameObject("GameDatabaseManager");
            dbManagerObj.AddComponent<GameDatabaseManager>();

            Debug.Log(" GameDatabaseManager creado automáticamente desde la pantalla de carga.");
        }
    }

    IEnumerator CargaRealista()
    {
        // 0 -> 70%
        while (barra != null && barra.fillAmount < 0.7f)
        {
            barra.fillAmount += Time.deltaTime * 0.5f;
            yield return null;
        }

        yield return new WaitForSeconds(0.8f);

        // 70 -> 100%
        while (barra != null && barra.fillAmount < 1f)
        {
            barra.fillAmount += Time.deltaTime * 0.5f;
            yield return null;
        }

        VerificarUsuarios();
    }

    void VerificarUsuarios()
    {
        if (terminado) return;
        terminado = true;

        // Redirige a la escena donde están los paneles de Registro / Login
        SceneManager.LoadScene("Registro");
    }
}