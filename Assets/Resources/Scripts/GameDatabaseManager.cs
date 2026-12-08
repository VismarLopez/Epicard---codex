using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;
using SQLite4Unity3d;

public class GameDatabaseManager : MonoBehaviour
{
    public static GameDatabaseManager Instance { get; private set; }
    public SQLiteConnection Connection { get; private set; }

    private string dbName = "juego_cartas.db";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            StartCoroutine(InicializarConexionYDatosMovil());
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Libera la conexión SQLite para evitar que Unity bloquee el archivo .db en el editor
    void OnApplicationQuit()
    {
        if (Connection != null)
        {
            Connection.Close();
            Connection = null;
        }
    }

    void OnDestroy()
    {
        if (Connection != null)
        {
            Connection.Close();
            Connection = null;
        }
    }

    // 1. CONEXIÓN Y CARGA AUTOMÁTICA DESDE STREAMING ASSETS
    private IEnumerator InicializarConexionYDatosMovil()
    {
        string filePath = Path.Combine(Application.persistentDataPath, dbName);

        if (!File.Exists(filePath))
        {
            string origenPath = Path.Combine(Application.streamingAssetsPath, dbName);

            if (origenPath.Contains("://") || origenPath.Contains("jar:"))
            {
                using (UnityWebRequest www = UnityWebRequest.Get(origenPath))
                {
                    yield return www.SendWebRequest();

                    if (www.result != UnityWebRequest.Result.Success)
                    {
                        Debug.LogError("Error al extraer la base de datos desde StreamingAssets: " + www.error);
                        yield break;
                    }

                    File.WriteAllBytes(filePath, www.downloadHandler.data);
                }
            }
            else
            {
                if (File.Exists(origenPath))
                {
                    File.Copy(origenPath, filePath);
                }
                else
                {
                    Debug.LogError("No se encontró el archivo de base de datos en: " + origenPath);
                }
            }

            Debug.Log("Base de datos copiada exitosamente al dispositivo.");
        }

        // Abrimos la conexión SQLite
        Connection = new SQLiteConnection(filePath, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create);
        Connection.Execute("PRAGMA foreign_keys = ON;");

        // Creamos las 11 tablas definitivas optimizadas
        Connection.CreateTable<Usuario>();
        Connection.CreateTable<Categoria>();
        Connection.CreateTable<Carta>();
        Connection.CreateTable<InventarioCarta>();
        Connection.CreateTable<Sobre>();
        Connection.CreateTable<CartaSobre>();
        Connection.CreateTable<Ejercicio>();
        Connection.CreateTable<DeslizaCarta>();
        Connection.CreateTable<FichaOracion>();
        Connection.CreateTable<CartaOracion>();
        Connection.CreateTable<CartaPregunta>();
        Connection.CreateTable<ProgresoEjercicio>();

        Debug.Log("Base de datos inicializada correctamente en: " + filePath);
    }

    // 2. MÉTODOS DE GESTIÓN Y CONSULTA (USUARIOS)

    public Usuario ObtenerUsuario(int idUsuario)
    {
        return Connection.Table<Usuario>().FirstOrDefault(u => u.id_usuario == idUsuario);
    }

    public bool ExisteUsuario(string nombre)
    {
        Usuario usuario = Connection.Table<Usuario>().FirstOrDefault(u => u.nombre == nombre);
        return usuario != null;
    }

    public bool ExisteEmail(string emailIngresado)
    {
        var u = Connection.Table<Usuario>().FirstOrDefault(x => x.email == emailIngresado);
        return u != null;
    }

    public Usuario ObtenerUsuarioParaLogin(string usuarioOCorreo, string passwordHash)
    {
        return Connection.Table<Usuario>().FirstOrDefault(u =>
            (u.nombre == usuarioOCorreo || u.email == usuarioOCorreo) && u.password_hash == passwordHash
        );
    }

    public bool RegistrarUsuario(string nombre, string email, string password)
    {
        try
        {
            var nuevoUsuario = new Usuario
            {
                nombre = nombre,
                email = email,
                password_hash = password,
                verificado = 0,
                moneda = 100
            };
            Connection.Insert(nuevoUsuario);

            // Asigna todas las cartas automáticamente al registrarse
            AsignarCartasIniciales(nuevoUsuario.id_usuario);

            return true;
        }
        catch
        {
            return false;
        }
    }

    // ==========================================
    // 3. MÉTODOS DE CARTAS E INVENTARIO
    // ==========================================

    public List<Carta> ObtenerTodasLasCartas()
    {
        return Connection.Table<Carta>().ToList();
    }

    public List<Carta> ObtenerCartasDeUsuario(int idUsuario)
    {
        string query = @"SELECT c.* FROM cartas c 
                         INNER JOIN inventario_cartas i ON c.id_carta = i.id_carta 
                         WHERE i.id_usuario = ? AND i.cantidad > 0";
        return Connection.Query<Carta>(query, idUsuario);
    }

    public void AgregarCartaAInventario(int idUsuario, int idCarta)
    {
        var registro = Connection.Table<InventarioCarta>()
            .FirstOrDefault(x => x.id_usuario == idUsuario && x.id_carta == idCarta);

        if (registro == null)
        {
            Connection.Insert(new InventarioCarta { id_usuario = idUsuario, id_carta = idCarta, cantidad = 1 });
        }
        else
        {
            registro.cantidad++;
            Connection.Update(registro);
        }
    }

    public void AsignarCartasIniciales(int idUsuario, int cantidadCartasIgnorada = 0)
    {
        var todasLasCartas = Connection.Table<Carta>().ToList();

        foreach (var carta in todasLasCartas)
        {
            var registroInventario = Connection.Table<InventarioCarta>()
                .FirstOrDefault(i => i.id_usuario == idUsuario && i.id_carta == carta.id_carta);

            if (registroInventario == null)
            {
                Connection.Insert(new InventarioCarta
                {
                    id_usuario = idUsuario,
                    id_carta = carta.id_carta,
                    cantidad = 1
                });
            }
            else
            {
                if (registroInventario.cantidad < 1)
                {
                    registroInventario.cantidad = 1;
                    Connection.Update(registroInventario);
                }
            }
        }

        Debug.Log("¡Se asignaron TODAS las cartas (" + todasLasCartas.Count + ") al inventario del usuario ID: " + idUsuario + "!");
    }

    public void ActualizarMonedas(int idUsuario, int nuevasMonedas)
    {
        var usuario = ObtenerUsuario(idUsuario);
        if (usuario != null)
        {
            usuario.moneda = nuevasMonedas;
            Connection.Update(usuario);
        }
    }

    // ==========================================
    // 4. MÉTODOS DE PROGRESO Y RETOMAR PARTIDA
    // ==========================================

    /// <summary>
    /// Registra o actualiza el progreso del ejercicio actual de forma limpia.
    /// </summary>
    public void RegistrarProgreso(int idUsuario, int idEjercicio, bool esCompletado)
    {
        var progreso = Connection.Table<ProgresoEjercicio>()
            .FirstOrDefault(p => p.id_usuario == idUsuario && p.id_ejercicio == idEjercicio);

        if (progreso == null)
        {
            Connection.Insert(new ProgresoEjercicio
            {
                id_usuario = idUsuario,
                id_ejercicio = idEjercicio,
                veces_jugado = 1,
                completado = esCompletado ? 1 : 0
            });
        }
        else
        {
            progreso.veces_jugado++;
            if (esCompletado) progreso.completado = 1;
            Connection.Update(progreso);
        }
    }

    /// <summary>
    /// Obtiene el siguiente ejercicio pendiente para la función de "Retomar Partida".
    /// </summary>
    public Ejercicio ObtenerSiguienteEjercicioPendiente(int idUsuario)
    {
        string query = @"
            SELECT e.* 
            FROM ejercicios e
            LEFT JOIN progreso_ejercicios p ON e.id_ejercicio = p.id_ejercicio AND p.id_usuario = ?
            WHERE (p.completado IS NULL OR p.completado = 0)
            ORDER BY e.id_ejercicio ASC
            LIMIT 1";

        var resultado = Connection.Query<Ejercicio>(query, idUsuario);
        return resultado.FirstOrDefault();
    }
    public Ejercicio ObtenerEjercicioPorId(int idEjercicio)
    {
        return Connection.Table<Ejercicio>()
            .FirstOrDefault(e => e.id_ejercicio == idEjercicio);
    }
    public List<Carta> ObtenerCartasDeOracion(int idEjercicio)
    {
        string query = @"
        SELECT c.*
        FROM cartas c
        INNER JOIN cartas_oracion co ON c.id_carta = co.id_carta
        WHERE co.id_ejercicio = ?
        ORDER BY co.posicion ASC";

        return Connection.Query<Carta>(query, idEjercicio);
    }

    public List<FichaOracion> ObtenerFichasDeOracion(int idEjercicio)
    {
        return Connection.Table<FichaOracion>()
            .Where(f => f.id_ejercicio == idEjercicio)
            .ToList();
    }
    public (int completados, int total) ObtenerProgreso(
    int idUsuario,
    string tipoEjercicio,
    string dificultad = null,
    string nombreCategoria = null)
    {
        if (Connection == null) return (0, 0);

        string sql = @"
        SELECT 
            COUNT(e.id_ejercicio) AS Total,
            COALESCE(SUM(CASE WHEN p.completado = 1 THEN 1 ELSE 0 END), 0) AS Completados
        FROM ejercicios e
        LEFT JOIN progreso_ejercicios p 
            ON e.id_ejercicio = p.id_ejercicio AND p.id_usuario = ?
        LEFT JOIN cartas c 
            ON e.id_carta = c.id_carta
        LEFT JOIN categorias cat 
            ON c.id_categoria = cat.id_categoria
        WHERE UPPER(TRIM(e.tipo_ejercicio)) = UPPER(TRIM(?))";

        List<object> parametros = new List<object> { idUsuario, tipoEjercicio };

        if (!string.IsNullOrWhiteSpace(dificultad))
        {
            sql += " AND UPPER(TRIM(e.dificultad)) = UPPER(TRIM(?))";
            parametros.Add(dificultad);
        }

        if (!string.IsNullOrWhiteSpace(nombreCategoria))
        {
            sql += " AND LOWER(TRIM(cat.nombre_categoria)) = LOWER(TRIM(?))";
            parametros.Add(nombreCategoria);
        }

        var fila = Connection.Query<ConteoProgreso>(sql, parametros.ToArray()).FirstOrDefault();
        int total = fila?.Total ?? 0;
        int completados = fila?.Completados ?? 0;

        return (completados, total);
    }

    private class ConteoProgreso
    {
        public int Total { get; set; }
        public int Completados { get; set; }
    }
}

// ==========================================
// 5. CLASES POCO (ESTRUCTURA DEFINITIVA)
// ==========================================

[Table("usuarios")]
public class Usuario
{
    [PrimaryKey, AutoIncrement]
    public int id_usuario { get; set; }
    public string nombre { get; set; }
    [Unique]
    public string email { get; set; }
    public string password_hash { get; set; }
    public string codigo { get; set; }
    public int verificado { get; set; }
    public int moneda { get; set; }
}

[Table("categorias")]
public class Categoria
{
    [PrimaryKey, AutoIncrement]
    public int id_categoria { get; set; }
    [Unique]
    public string nombre_categoria { get; set; }
}

[Table("cartas")]
public class Carta
{
    [PrimaryKey, AutoIncrement]
    public int id_carta { get; set; }
    public int id_categoria { get; set; }
    public string palabra { get; set; }
    public string subtitulo { get; set; }
    public string significado { get; set; }
    public string rareza { get; set; }
}

[Table("inventario_cartas")]
public class InventarioCarta
{
    public int id_usuario { get; set; }
    public int id_carta { get; set; }
    public int cantidad { get; set; }
}

[Table("sobres")]
public class Sobre
{
    [PrimaryKey, AutoIncrement]
    public int id_sobre { get; set; }
    public string nombre_sobre { get; set; }
    public int costo_monedas { get; set; }
}

[Table("cartas_sobre")]
public class CartaSobre
{
    public int id_sobre { get; set; }
    public int id_carta { get; set; }
    public float probabilidad { get; set; }
}

[Table("ejercicios")]
public class Ejercicio
{
    [PrimaryKey, AutoIncrement]
    public int id_ejercicio { get; set; }
    public string tipo_ejercicio { get; set; } // "ADIVINA", "DESLIZA", "ORACION", "PREGUNTA"
    public string dificultad { get; set; }     // "BASICO", "MEDIO", "AVANZADO"

    // Para minijuegos amarrados a cartas individuales (Adivina / Desliza)
    public int? id_carta { get; set; }

    // Para minijuegos de Oración
    public string texto_correcto { get; set; }
    public string traduccion { get; set; }

    // Para minijuegos de Pregunta
    public string pregunta { get; set; }
    public string respuesta_correcta { get; set; }
}

[Table("desliza_cartas")]
public class DeslizaCarta
{
    [PrimaryKey]
    public int id_ejercicio { get; set; }
    public int id_carta { get; set; }
    public string palabra_incorrecta { get; set; }
}

[Table("fichas_oracion")]
public class FichaOracion
{
    [PrimaryKey, AutoIncrement]
    public int id_ficha { get; set; }
    public int id_ejercicio { get; set; }
    public string texto_ficha { get; set; } 
    public int orden_correcto { get; set; }
}

[Table("cartas_oracion")]
public class CartaOracion
{
    public int id_ejercicio { get; set; }
    public int id_carta { get; set; }
    public int posicion { get; set; }
}

[Table("cartas_pregunta")]
public class CartaPregunta
{
    public int id_ejercicio { get; set; }
    public int id_carta { get; set; }
}

[Table("progreso_ejercicios")]
public class ProgresoEjercicio
{
    [PrimaryKey, AutoIncrement]
    public int id_progreso { get; set; }
    public int id_usuario { get; set; }
    public int id_ejercicio { get; set; }
    public int veces_jugado { get; set; }
    public int completado { get; set; }         // 0 = Pendiente, 1 = Resuelto con éxito
}