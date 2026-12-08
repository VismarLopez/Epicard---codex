using UnityEngine;

public static class SesionUsuario
{
    public static int idUsuarioActual = -1;
    public static string nombreUsuario = "";
    public static string emailUsuario = "";

    public static bool HaySesionActiva
    {
        get { return idUsuarioActual > 0; }
    }

    public static void CerrarSesion()
    {
        idUsuarioActual = -1;
        nombreUsuario = "";
        emailUsuario = "";

        PlayerPrefs.DeleteKey("UltimoUsuarioID");
        PlayerPrefs.DeleteKey("UltimoUsuarioNombre");
        PlayerPrefs.Save();
    }
}