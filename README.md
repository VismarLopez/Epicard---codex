# Epicard---codex
Juego interactivo orientado al aprendizaje del idioma inglés mediante  cartas, ejercicios de vocabulario, formación de oraciones, preguntas y práctica de canto.

## 1. Enlaces del proyecto y herramientas

- **Repositorio oficial en GitHub:** https://github.com/VismarLopez/Epicard---codex
- **Descarga directa del código fuente (ZIP):** https://github.com/VismarLopez/Epicard---codex/archive/refs/heads/main.zip
- **Descarga de Unity Hub:** https://unity.com/download
- **DB Browser for SQLite (opcional, para visualizar la base de datos):** https://sqlitebrowser.org/dl/

---

## 2. Prerrequisitos (Instalar antes de descargar el proyecto)

Antes de abrir el proyecto, asegúrate de contar con lo siguiente en tu computadora:

1. **Sistema operativo:** Windows 10 o Windows 11 (64 bits), macOS o Linux compatible con Unity 2022.
2. **Unity Hub:**
   - Ingresa a https://unity.com/download y descarga el instalador de **Unity Hub**.
   - Ejecuta el instalador, completa la instalación e inicia sesión con una cuenta gratuita de Unity (Unity ID).
3. **Editor de Unity 2022:**
   - Abre **Unity Hub**, ve a la pestaña **Installs** (Instalaciones) y haz clic en **Install Editor**.
   - Selecciona una versión **Unity 2022.x (LTS)** (por ejemplo `2022.3.x`). Si no aparece en la lista rápida, búscala en https://unity.com/releases/editor/archive y haz clic en el botón **Unity Hub** de esa versión.
   - Durante la instalación, deja marcadas las opciones predeterminadas y espera a que finalice la descarga e instalación.
4. **Descompresor de archivos ZIP:**
   - Windows incluye extractor integrado (clic derecho > *Extraer todo*), o puedes usar WinRAR / 7-Zip.
5. **DB Browser for SQLite (Opcional):**
   - Solo si deseas inspeccionar las tablas de usuarios o cartas manualmente: descárgalo e instálalo desde https://sqlitebrowser.org/dl/.

---

## 3. Pasos para descargar y preparar el proyecto

1. **Descargar el archivo ZIP desde GitHub:**
   - Opción A (enlace directo): Haz clic en https://github.com/VismarLopez/Epicard---codex/archive/refs/heads/main.zip para iniciar la descarga automática.
   - Opción B (desde la página del repositorio): Entra a https://github.com/VismarLopez/Epicard---codex, haz clic en el botón verde **`<> Code`** (arriba a la derecha de la lista de archivos) y selecciona **`Download ZIP`**.
2. **Descomprimir la carpeta:**
   - Ubica el archivo descargado (llamado `Epicard---codex-main.zip`) en tu carpeta de *Descargas*.
   - Haz clic derecho sobre él y selecciona **Extraer todo...**.
   - Elige una ruta corta y sencilla, por ejemplo `C:\Epicard`, para evitar errores por rutas demasiado largas en Windows.
3. **Verificar el contenido extraído:**
   - Abre la carpeta extraída (`Epicard---codex-main`) y confirma que adentro se encuentran las tres carpetas principales del proyecto: `Assets`, `Packages` y `ProjectSettings`.

---

## 4. Pasos para abrir y configurar el proyecto en Unity

1. **Agregar el proyecto a Unity Hub:**
   - Abre **Unity Hub**.
   - Ve a la pestaña **Projects** (Proyectos) y haz clic en el botón **Add** (o **Open** > **Add project from disk**).
   - Navega hasta la carpeta extraída (`C:\Epicard\Epicard---codex-main`), selecciónala y haz clic en **Open** (o **Select Folder**).
2. **Seleccionar la versión de Unity y abrir:**
   - En la lista de proyectos de Unity Hub aparecerá `Epicard---codex-main`. Verifica que en la columna *Editor Version* tenga asignada **Unity 2022.x**.
   - Haz clic sobre el nombre del proyecto para abrirlo.
3. **Esperar la importación inicial:**
   - La primera vez que se abre el proyecto, Unity reconstruirá automáticamente las carpetas locales (`Library`, `Logs`, `UserSettings`) e importará todos los scripts, fuentes, imágenes y paquetes.
   - Espera a que desaparezca la barra de progreso y termine de cargar por completo (puede tardar entre 2 y 5 minutos según tu equipo).
4. **Verificar las escenas en Build Settings:**
   - En el menú superior de Unity, haz clic en **File > Build Settings...**.
   - Verifica que en la lista **Scenes In Build** aparezcan las escenas del proyecto y que tengan marcada su casilla de verificación a la izquierda, con **`EscenaCarga`** como punto de inicio / primera escena.
   - Si la lista aparece vacía o falta `EscenaCarga` u otra escena, abre la carpeta `Assets>Scene` en el panel **Project** (abajo), busca el archivo **`EscenaCarga`** (y demás escenas del juego) y arrástralos dentro de **Scenes In Build** en orden(1 EscenaCarga, 2 Registro, 3 MenuJuego). Cierra la ventana de *Build Settings*.
5. **Configurar la vista de pantalla (Game View / Simulator):**
   - Haz clic en la pestaña **Game** (junto a la pestaña *Scene* en el panel central).
     - **Opción 1 (Simulator):** Cambia a la vista **Simulator** y selecciona el dispositivo **Samsung Galaxy J7 2017** para probar cómo se ajusta la interfaz en un equipo móvil.
     - **Opción 2 (Resolución personalizada):** En la barra superior de la pestaña **Game**, abre el desplegable de resolución/aspecto (donde dice *Free Aspect* o una resolución), haz clic en `+` para crear una configuración personalizada llamada **`Android (1080x1920)`** (`1080` de ancho × `1920` de alto) y selecciónala para que los elementos de interfaz se visualicen correctamente.

---

## 5. Pasos para ejecutar y probar el proyecto

1. **Abrir la escena inicial (`EscenaCarga`):**
   - En el panel inferior **Project**, entra a la carpeta `Assets/Scene` y haz doble clic sobre **`EscenaCarga`** para cargarla como punto de inicio.
2. **Iniciar la ejecución:**
   - Haz clic en el botón **Play** (`▶`) ubicado en el centro de la barra superior del editor de Unity.
   - Espera a que el botón se ilumine y la aplicación corra dentro de la pestaña **Game**.
3. **Iniciar sesión o crear un usuario:**
   - **Opción 1 — Usuario de pruebas:** Inicia sesión con el usuario **`Prueba`** y la contraseña **`1234`**.
   - **Opción 2 — Crear usuario nuevo:** Si prefieres probar el flujo de registro desde cero, utiliza la opción de **crear usuario** en la aplicación para registrar una cuenta nueva y luego entrar con ella.
4. **Probar el juego:**
   - Una vez dentro, navega por las pantallas del juego, revisa cartas/inventario o mecánicas disponibles según el flujo de la aplicación.
5. **Detener la ejecución:**
   - Cuando termines de probar, vuelve a hacer clic en el botón **Play** (`▶`) en la barra superior para detener el modo de ejecución.

---

## 6. Estructura del repositorio y notas técnicas

- **`Assets/`**: Contiene todo el código fuente en C# (`Scripts`), escenas (incluida `EscenaCarga`), prefabs, gráficos, sonidos, fuentes de TextMeshPro y el archivo de base de datos SQLite.
- **`Packages/`**: Define las dependencias oficiales de Unity (`manifest.json` y `packages-lock.json`).
- **`ProjectSettings/`**: Contiene la configuración global del proyecto, etiquetas, capas, ajustes de pantalla y lista de escenas en *Build Settings*.
- **Base de datos SQLite:** El proyecto utiliza `SQLite4Unity3d` para gestionar tablas locales (`usuarios`, `cartas`, `inventario_cartas`). Las contraseñas de usuario se almacenan encriptadas mediante **SHA-256**.

---

## 7. Autor

- **Vismar Lopez Toco**
