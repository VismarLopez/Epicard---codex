using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Networking;
using TMPro;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Text;
using System.Collections;
using System;
using System.Linq;

public class RegistroManager : MonoBehaviour
{
    [Header("Paneles")]
    public GameObject panelRegistro;
    public GameObject panelVerificacion;

    [Header("Referencias de InputFields (Registro)")]
    public TMP_InputField inputNombre;
    public TMP_InputField inputEmail;
    public TMP_InputField inputPassword;

    [Header("Avisos de Error (Registro)")]
    public TMP_Text textoErrorNombre;
    public TMP_Text textoErrorEmail;
    public TMP_Text textoErrorPassword;
    public TMP_Text textoErrorGeneral;

    [Header("Referencias UI (Verificación)")]
    public TMP_InputField inputCodigo;
    public TMP_Text textoErrorCodigo;
    public TMP_Text textoEstadoEnvio;

    private bool mostrando = false;

    [Header("Configuración EmailJS")]
    private string serviceID = "service_nvmhsjt";
    private string templateID = "template_py3i1hi";
    private string publicKey = "0YG7t8Nr3dnultXVi";
    private string privateKey = "e27IQzJhGv9H0fpPzMVgj";

    // Variables temporales
    private string tempNombre;
    private string tempEmail;
    private string tempPasswordHash;
    private string codigoGenerado;
    private int tempID;

    void Start()
    {
        LimpiarAvisosDeError();

        if (panelRegistro != null) panelRegistro.SetActive(true);
        if (panelVerificacion != null) panelVerificacion.SetActive(false);
    }

    public void MostrarContra()
    {
        mostrando = !mostrando;
        inputPassword.contentType = mostrando ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
        inputPassword.ForceLabelUpdate();
        inputPassword.ActivateInputField();
    }

    // PASO 1: Validar, guardar como NO VERIFICADO (verificado = 0) en SQLite y enviar código
    public void BotonCrear()
    {
        Debug.Log(" Se hizo clic en el botón Crear Cuenta");
        LimpiarAvisosDeError();

        if (inputNombre == null || inputEmail == null || inputPassword == null)
        {
            Debug.LogError(" Error: Uno o más InputFields no están asignados en el Inspector de Unity.");
            MostrarError(textoErrorGeneral, "Faltan referencias de campos en Unity");
            return;
        }

        string nombre = inputNombre.text.Trim();
        string email = inputEmail.text.Trim();
        string password = inputPassword.text.Trim();

        bool hayError = false;

        if (string.IsNullOrEmpty(nombre)) { MostrarError(textoErrorNombre, "Ingresa un nombre de usuario"); hayError = true; }
        if (string.IsNullOrEmpty(email)) { MostrarError(textoErrorEmail, "Ingresa tu correo electrónico"); hayError = true; }
        if (string.IsNullOrEmpty(password)) { MostrarError(textoErrorPassword, "Ingresa una contraseña"); hayError = true; }

        if (hayError) return;

        if (!Regex.IsMatch(nombre, @"^[a-zA-Z0-9]+$"))
        {
            MostrarError(textoErrorNombre, "El usuario solo debe tener letras y números");
            return;
        }

        if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            MostrarError(textoErrorEmail, "Ingresa un correo válido");
            return;
        }

        if (password.Length < 4)
        {
            MostrarError(textoErrorPassword, "La contraseña debe tener al menos 4 caracteres");
            return;
        }

        try
        {
            if (GameDatabaseManager.Instance == null || GameDatabaseManager.Instance.Connection == null)
            {
                Debug.LogError(" GameDatabaseManager o Connection es NULL.");
                MostrarError(textoErrorGeneral, "Error: La base de datos no está inicializada");
                return;
            }

            var conexion = GameDatabaseManager.Instance.Connection;

            // Verificar si el usuario ya existe en SQLite
            Usuario usuarioExistente = conexion.Table<Usuario>().FirstOrDefault(u => u.nombre.ToLower() == nombre.ToLower());
            if (usuarioExistente != null)
            {
                MostrarError(textoErrorNombre, "Ese usuario ya existe");
                return;
            }

            // Verificar si el correo ya está registrado Y verificado (verificado == 1)
            Usuario correoVerificadoExistente = conexion.Table<Usuario>().FirstOrDefault(u => u.email.ToLower() == email.ToLower() && u.verificado == 1);
            if (correoVerificadoExistente != null)
            {
                MostrarError(textoErrorEmail, "Ese correo ya está registrado y verificado");
                return;
            }

            tempNombre = nombre;
            tempEmail = email;
            tempPasswordHash = EncriptarPassword(password);
            codigoGenerado = UnityEngine.Random.Range(1000, 10000).ToString();

            // Creamos el objeto Usuario con verificado = 0 y guardamos el código temporalmente
            Usuario nuevoUsuario = new Usuario
            {
                nombre = tempNombre,
                email = tempEmail,
                password_hash = tempPasswordHash,
                codigo = codigoGenerado,
                verificado = 0,
                moneda = 100 // Monedas de regalo iniciales
            };

            conexion.Insert(nuevoUsuario);
            tempID = nuevoUsuario.id_usuario;
            Debug.Log(" Usuario guardado en SQLite con ID: " + tempID);

            if (panelRegistro != null) panelRegistro.SetActive(false);
            if (panelVerificacion != null) panelVerificacion.SetActive(true);

            StartCoroutine(EnviarCorreoConfirmacion(tempEmail, codigoGenerado));
        }
        catch (Exception ex)
        {
            Debug.LogError(" Excepción en BotonCrear: " + ex.ToString());
            MostrarError(textoErrorGeneral, "Error al procesar registro: " + ex.Message);
        }
    }

    private IEnumerator EnviarCorreoConfirmacion(string correoDestino, string codigo)
    {
        if (textoEstadoEnvio != null) textoEstadoEnvio.text = "Enviando código de verificación...";

        string url = "https://api.emailjs.com/api/v1.0/email/send";
        string jsonBody = "{" +
            "\"service_id\": \"" + serviceID + "\"," +
            "\"template_id\": \"" + templateID + "\"," +
            "\"user_id\": \"" + publicKey + "\"," +
            "\"accessToken\": \"" + privateKey + "\"," +
            "\"template_params\": {" +
                "\"to_email\": \"" + correoDestino + "\"," +
                "\"codigo\": \"" + codigo + "\"" +
            "}" +
        "}";

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                if (textoEstadoEnvio != null) textoEstadoEnvio.text = "¡Código enviado a tu correo!";
                Debug.Log(" Correo de verificación enviado con éxito.");
            }
            else
            {
                if (textoEstadoEnvio != null) textoEstadoEnvio.text = "Error al enviar el código. Revisa tu conexión.";
                Debug.LogError(" Error EmailJS: " + request.downloadHandler.text);
            }
        }
    }

    // PASO 2: Confirmar Código, Validar en SQLite y Asignar Cartas Iniciales
    public void BotonConfirmarCodigo()
    {
        string codigoIngresado = inputCodigo.text.Trim();

        if (string.IsNullOrEmpty(codigoIngresado))
        {
            MostrarError(textoErrorCodigo, "Por favor, ingresa el código");
            return;
        }

        try
        {
            var conexion = GameDatabaseManager.Instance.Connection;

            Usuario usuarioAChequear = conexion.Table<Usuario>().FirstOrDefault(u =>
                u.email.ToLower() == tempEmail.ToLower() && u.codigo == codigoIngresado
            );

            if (usuarioAChequear != null)
            {
                usuarioAChequear.verificado = 1;
                conexion.Update(usuarioAChequear);

                // 🎁 ASIGNAR CARTAS INICIALES AL INVENTARIO DEL NUEVO USUARIO
                if (GameDatabaseManager.Instance != null)
                {
                    GameDatabaseManager.Instance.AsignarCartasIniciales(usuarioAChequear.id_usuario);
                }

                PlayerPrefs.SetInt("UltimoUsuarioID", usuarioAChequear.id_usuario);
                PlayerPrefs.SetString("UltimoUsuarioNombre", usuarioAChequear.nombre);
                PlayerPrefs.Save();

                SceneManager.LoadScene("Menujuego");
            }
            else
            {
                MostrarError(textoErrorCodigo, "Código incorrecto o inválido.");
            }
        }
        catch (Exception ex)
        {
            MostrarError(textoErrorCodigo, "Error al verificar: " + ex.Message);
        }
    }

    public void BotonVolverAlRegistro()
    {
        panelVerificacion.SetActive(false);
        panelRegistro.SetActive(true);
        inputCodigo.text = "";
        if (textoErrorCodigo != null) textoErrorCodigo.text = "";
        if (textoEstadoEnvio != null) textoEstadoEnvio.text = "";
    }

    public void BotonIrALogin()
    {
        SceneManager.LoadScene("Login");
    }

    private void LimpiarAvisosDeError()
    {
        if (textoErrorNombre != null) textoErrorNombre.text = "";
        if (textoErrorEmail != null) textoErrorEmail.text = "";
        if (textoErrorPassword != null) textoErrorPassword.text = "";
        if (textoErrorGeneral != null) textoErrorGeneral.text = "";
        if (textoErrorCodigo != null) textoErrorCodigo.text = "";
    }

    private void MostrarError(TMP_Text componenteTexto, string mensaje)
    {
        if (componenteTexto != null)
        {
            componenteTexto.text = mensaje;
        }
        else
        {
            Debug.LogWarning(" Intento de mostrar error pero el TMP_Text es NULL: " + mensaje);
        }
    }

    private string EncriptarPassword(string passwordOriginal)
    {
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(passwordOriginal));
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < bytes.Length; i++)
            {
                builder.Append(bytes[i].ToString("x2"));
            }
            return builder.ToString();
        }
    }
}