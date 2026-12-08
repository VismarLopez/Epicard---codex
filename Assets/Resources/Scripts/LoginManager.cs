using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LoginManager : MonoBehaviour
{
    [Header("Paneles (Pantallas)")]
    public GameObject panelLogin;
    public GameObject panelRegistro;
    public GameObject panelCambiarPassword;

    [Header("Referencias de InputFields")]
    public TMP_InputField inputUsuarioOCorreo;
    public TMP_InputField inputPassword;

    [Header("Avisos de Error por Campo")]
    public TMP_Text textoErrorIdentificador;
    public TMP_Text textoErrorPassword;
    public TMP_Text textoErrorGeneral;

    void Start()
    {
        if (panelLogin != null) panelLogin.SetActive(true);
        if (panelRegistro != null) panelRegistro.SetActive(false);
        if (panelCambiarPassword != null) panelCambiarPassword.SetActive(false);

        LimpiarAvisosDeError();
    }

    public void MostrarPanelLogin()
    {
        if (panelLogin != null) panelLogin.SetActive(true);
        if (panelRegistro != null) panelRegistro.SetActive(false);
        if (panelCambiarPassword != null) panelCambiarPassword.SetActive(false);
        LimpiarAvisosDeError();
    }

    public void MostrarPanelRegistro()
    {
        if (panelLogin != null) panelLogin.SetActive(false);
        if (panelRegistro != null) panelRegistro.SetActive(true);
        if (panelCambiarPassword != null) panelCambiarPassword.SetActive(false);
        LimpiarAvisosDeError();
    }

    public void MostrarPanelCambiarPassword()
    {
        if (panelLogin != null) panelLogin.SetActive(false);
        if (panelRegistro != null) panelRegistro.SetActive(false);
        if (panelCambiarPassword != null) panelCambiarPassword.SetActive(true);
        LimpiarAvisosDeError();
    }

    public void BotonIniciarSesion()
    {
        LimpiarAvisosDeError();

        string identificador = inputUsuarioOCorreo.text.Trim();
        string passwordIngresada = inputPassword.text.Trim();

        bool hayError = false;

        if (string.IsNullOrEmpty(identificador))
        {
            MostrarError(textoErrorIdentificador, "Ingresa tu usuario o correo");
            hayError = true;
        }

        if (string.IsNullOrEmpty(passwordIngresada))
        {
            MostrarError(textoErrorPassword, "Ingresa tu contraseña");
            hayError = true;
        }

        if (hayError) return;

        try
        {
            // Verificamos si el gestor de base de datos está disponible
            if (GameDatabaseManager.Instance == null || GameDatabaseManager.Instance.Connection == null)
            {
                MostrarError(textoErrorGeneral, "Error: La base de datos no está inicializada");
                return;
            }

            var conexion = GameDatabaseManager.Instance.Connection;

            // Buscamos el usuario por nombre o por correo en la tabla 'usuarios'
            // Nota: SQLite4Unity3d permite consultas LINQ directas sobre la tabla
            Usuario usuarioEncontrado = conexion.Table<Usuario>().FirstOrDefault(u =>
                u.nombre.ToLower() == identificador.ToLower() ||
                u.email.ToLower() == identificador.ToLower()
            );

            if (usuarioEncontrado == null)
            {
                MostrarError(textoErrorIdentificador, "El usuario o correo no existe");
                return;
            }

            // Encriptamos la contraseña ingresada para compararla con la de la base de datos
            string passwordHashIngresada = EncriptarPassword(passwordIngresada);

            if (usuarioEncontrado.password_hash == passwordHashIngresada)
            {
                // Validamos si la cuenta está verificada (campo verificado == 1)
                if (usuarioEncontrado.verificado == 1)
                {
                    // Guardamos los datos de sesión globales (puedes crear una clase SesionUsuario si la usas)
                    // SesionUsuario.idUsuarioActual = usuarioEncontrado.id_usuario;
                    // SesionUsuario.nombreUsuario = usuarioEncontrado.nombre;
                    // SesionUsuario.emailUsuario = usuarioEncontrado.email;

                    PlayerPrefs.SetInt("UltimoUsuarioID", usuarioEncontrado.id_usuario);
                    PlayerPrefs.SetString("UltimoUsuarioNombre", usuarioEncontrado.nombre);
                    PlayerPrefs.Save();

                    SceneManager.LoadScene("Menujuego");
                }
                else
                {
                    MostrarError(textoErrorGeneral, "Tu cuenta no ha sido verificada por correo");
                }
            }
            else
            {
                MostrarError(textoErrorPassword, "Contraseña incorrecta");
            }
        }
        catch (Exception ex)
        {
            MostrarError(textoErrorGeneral, "Error al iniciar sesión: " + ex.Message);
        }
    }

    public void BotonIrARegistro()
    {
        // Si tienes el registro en otra escena, usa SceneManager.LoadScene("Registro");
        // Si lo manejas por paneles en la misma escena, usa MostrarPanelRegistro();
        MostrarPanelRegistro();
    }

    private void LimpiarAvisosDeError()
    {
        if (textoErrorIdentificador != null) textoErrorIdentificador.text = "";
        if (textoErrorPassword != null) textoErrorPassword.text = "";
        if (textoErrorGeneral != null) textoErrorGeneral.text = "";
    }

    private void MostrarError(TMP_Text componenteTexto, string mensaje)
    {
        if (componenteTexto != null) componenteTexto.text = mensaje;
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