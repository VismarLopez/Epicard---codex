using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System;
using System.Linq; // Necesario para consultas LINQ (.FirstOrDefault)

public class RecuperarPasswordManager : MonoBehaviour
{
    [Header("Referencias UI (Pantalla Recuperación)")]
    public TMP_InputField inputEmail;
    public TMP_InputField inputCodigo;
    public TMP_InputField inputNuevaPassword;

    [Header("Avisos de Error por Campo")]
    public TMP_Text textoErrorEmail;
    public TMP_Text textoErrorCodigo;
    public TMP_Text textoErrorNuevaPassword;
    public TMP_Text textoEstado;

    [Header("Configuración EmailJS")]
    private string serviceID = "service_nvmhsjt";
    private string templateID = "template_py3i1hi";
    private string publicKey = "0YG7t8Nr3dnultXVi";
    private string privateKey = "e27IQzJhGv9H0fpPzMVgj";

    private bool mostrando = false;

    void Start()
    {
        LimpiarAvisosDeError();
    }

    public void MostrarContra()
    {
        mostrando = !mostrando;
        if (inputNuevaPassword != null)
        {
            inputNuevaPassword.contentType = mostrando ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
            inputNuevaPassword.ForceLabelUpdate();
        }
    }

    // ACCIÓN: Botón "Obtener Código"
    public void BotonObtenerCodigo()
    {
        LimpiarAvisosDeError();

        string email = inputEmail.text.Trim();

        // 1. Validar correo vacío
        if (string.IsNullOrEmpty(email))
        {
            MostrarError(textoErrorEmail, "Ingresa tu correo electronico");
            return;
        }

        // 2. Validar formato de correo
        if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            MostrarError(textoErrorEmail, "Ingresa un correo valido");
            return;
        }

        try
        {
            if (GameDatabaseManager.Instance == null || GameDatabaseManager.Instance.Connection == null)
            {
                MostrarEstado("Error: Base de datos no inicializada");
                return;
            }

            var conexion = GameDatabaseManager.Instance.Connection;

            // 3. Validar existencia en SQLite
            Usuario usuario = conexion.Table<Usuario>().FirstOrDefault(u => u.email.ToLower() == email.ToLower());
            if (usuario == null)
            {
                MostrarError(textoErrorEmail, "El correo no esta registrado");
                return;
            }

            string codigoCuatroDigitos = UnityEngine.Random.Range(1000, 10000).ToString();

            // Guardar/Actualizar el código de recuperación en la tabla 'usuarios'
            usuario.codigo = codigoCuatroDigitos;
            conexion.Update(usuario);

            StartCoroutine(EnviarCorreoHttp(email, codigoCuatroDigitos));
        }
        catch (Exception ex)
        {
            MostrarEstado("Error: " + ex.Message);
        }
    }

    private IEnumerator EnviarCorreoHttp(string correoDestino, string codigo)
    {
        MostrarEstado("Enviando codigo...");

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
                MostrarEstado("Codigo en tu correo");
            }
            else
            {
                MostrarEstado("Error al enviar correo");
                Debug.LogError("Error EmailJS: " + request.error + " | " + request.downloadHandler.text);
            }
        }
    }

    // ACCIÓN: Botón "Confirmar"
    public void BotonConfirmarCambio()
    {
        LimpiarAvisosDeError();

        string email = inputEmail.text.Trim();
        string codigo = inputCodigo.text.Trim();
        string nuevaPass = inputNuevaPassword.text;

        bool hayError = false;

        if (string.IsNullOrEmpty(email))
        {
            MostrarError(textoErrorEmail, "Ingresa tu correo electronico");
            hayError = true;
        }
        else if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            MostrarError(textoErrorEmail, "Ingresa un correo valido");
            hayError = true;
        }

        if (string.IsNullOrEmpty(codigo))
        {
            MostrarError(textoErrorCodigo, "Ingresar codigo");
            hayError = true;
        }

        if (string.IsNullOrEmpty(nuevaPass))
        {
            MostrarError(textoErrorNuevaPassword, "Ingresa una nueva contraseña");
            hayError = true;
        }

        if (hayError) return;

        if (nuevaPass.Length < 4)
        {
            MostrarError(textoErrorNuevaPassword, "La contraseña debe tener al menos 4 caracteres");
            return;
        }

        string nuevaPassHash = EncriptarPassword(nuevaPass);

        try
        {
            var conexion = GameDatabaseManager.Instance.Connection;

            // Validar código y actualizar la contraseña en SQLite
            Usuario usuario = conexion.Table<Usuario>().FirstOrDefault(u =>
                u.email.ToLower() == email.ToLower() && u.codigo == codigo
            );

            if (usuario != null)
            {
                usuario.password_hash = nuevaPassHash;
                usuario.codigo = ""; // Limpiar el código temporal usado
                conexion.Update(usuario);

                MostrarEstado("¡Cambio exitoso!");
                if (inputCodigo != null) inputCodigo.text = "";
                if (inputNuevaPassword != null) inputNuevaPassword.text = "";
            }
            else
            {
                MostrarError(textoErrorCodigo, "Codigo incorrecto");
            }
        }
        catch (Exception ex)
        {
            MostrarEstado("Error: " + ex.Message);
        }
    }

    private void LimpiarAvisosDeError()
    {
        if (textoErrorEmail != null) textoErrorEmail.text = "";
        if (textoErrorCodigo != null) textoErrorCodigo.text = "";
        if (textoErrorNuevaPassword != null) textoErrorNuevaPassword.text = "";
        if (textoEstado != null) textoEstado.text = "";
    }

    private void MostrarError(TMP_Text componenteTexto, string mensaje)
    {
        if (componenteTexto != null)
        {
            componenteTexto.text = mensaje;
        }
    }

    private void MostrarEstado(string mensaje)
    {
        if (textoEstado != null) textoEstado.text = mensaje;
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