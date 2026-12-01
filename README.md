<p align="center">
  <img src="docs/images/banner.png" alt="Productivity Wallpaper" width="100%">
</p>

<p align="center">
  <img alt="C#" src="https://img.shields.io/badge/C%23-12-7B61FF?logo=dotnet&logoColor=white">
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white">
  <img alt="WPF" src="https://img.shields.io/badge/UI-WPF%20%2B%20MVVM-2A2D3A">
  <img alt="Windows" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white">
  <img alt="Licencia MIT" src="https://img.shields.io/badge/licencia-MIT-34C759">
  <a href="../../releases/latest"><img alt="Última versión" src="https://img.shields.io/github/v/release/franbarreto/ProductivityWallpaper?label=versi%C3%B3n&color=0A84FF"></a>
</p>

<p align="center">
  <a href="../../releases/latest"><b>⬇️ Descargar la última versión</b></a>
</p>

App de escritorio para **Windows 10/11** que convierte tu fondo de pantalla en un recordatorio de lo que querés tener presente. Elegís tus intereses, un estilo visual y cada cuánto querés que cambie, y la app aplica automáticamente un wallpaper con una frase acorde.

Funciona **sin conexión a internet, sin cuentas y sin recopilar datos**. Hecha con C#, .NET 8 y WPF.

## Capturas

| Vista previa | Ajustes |
|---|---|
| ![Vista previa del wallpaper](docs/images/captura-vista-previa.png) | ![Ajustes](docs/images/captura-ajustes.png) |

## Características

- 92 frases en **español e inglés**, con selección por categoría y estilo, sin repeticiones seguidas.
- Intereses: disciplina, motivación, enfoque, estudio, trabajo, entrenamiento, productividad, estoicismo, fe y superación personal.
- Estilos: minimalista, oscuro, claro, naturaleza, abstracto y elegante.
- Cambio automático (cada 15 min, 30 min, 1 h, 3 h o una vez al día) o manual, con pausa y reanudación.
- Se ejecuta en segundo plano desde la **bandeja del sistema** y puede iniciarse con Windows (arranca escondida en la bandeja, sin abrir ventanas).
- **Widgets de escritorio**: reloj (en tamaño grande sirve como "hora de fondo") y progreso del día. Se arrastran y recuerdan su posición.
- **Modo de rendimiento Bajo o Alto**, para equipos modestos.
- Interfaz minimalista estilo iOS, con pantalla de inicio animada y transiciones suaves.
- **Versión portable**: guarda sus datos junto a la app y no toca tu perfil de Windows.

## Descargar

Andá a la sección [**Releases**](../../releases/latest) y bajá uno de estos archivos:

| Archivo | Para qué |
|---|---|
| `ProductivityWallpaper-X.Y.Z-Setup.exe` | **Recomendado.** Instalador: se instala solo para tu usuario (no pide permisos de administrador), crea el acceso en el Menú Inicio y se desinstala desde *Configuración > Aplicaciones*. |
| `ProductivityWallpaper-X.Y.Z-Autonomo.zip` | Versión portable: incluye todo lo necesario, no hace falta instalar nada. |
| `ProductivityWallpaper-X.Y.Z-Liviana.zip` | Portable que pesa mucho menos, pero necesita el [Runtime de escritorio de .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0). |
| `SHA256SUMS.txt` | Huellas para verificar que la descarga no fue alterada. |

Con las versiones portables, descomprimí la carpeta donde quieras y abrí `Iniciar.bat` (o `ProductivityWallpaper.exe`). Para quitarlas, elegí **Salir** en el ícono de la bandeja y borrá la carpeta.

### Si Windows muestra "Windows protegió su PC"

La app **todavía no tiene firma digital**, por eso SmartScreen la advierte con cualquier programa nuevo. Hacé clic en **Más información** y después en **Ejecutar de todas formas**.

Para comprobar que el archivo es el original, comparalo con `SHA256SUMS.txt`:

```powershell
Get-FileHash .\ProductivityWallpaper-X.Y.Z-Setup.exe -Algorithm SHA256
```

En equipos de empresas o instituciones, una política de seguridad (por ejemplo, una regla de Microsoft Defender que bloquea ejecutables poco conocidos) puede impedir abrir el `.exe`. En ese caso usá la versión **Liviana** con `Iniciar.bat`, que abre la app a través de `dotnet`.

## Compilar desde el código

Requisitos: Windows 10/11 y el [SDK de .NET 8](https://dotnet.microsoft.com/download/dotnet/8.0) o posterior.

Cloná el repositorio (botón verde **Code** de esta página, o **Open with GitHub Desktop**) y desde la carpeta del proyecto ejecutá:

```powershell
dotnet run --project src/ProductivityWallpaper.App
```

Para generar las versiones portables (`portable\*.zip`) y el instalador (`installer\output\*-Setup.exe`):

```powershell
powershell -ExecutionPolicy Bypass -File .\Crear-Portable.ps1 -Instalador
```

El instalador usa [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup`); sin `-Instalador` solo se generan los `.zip`. El script del instalador está en `installer/`. Los pasos detallados y las pruebas manuales están en [docs/NOTAS-DE-DESARROLLO.md](docs/NOTAS-DE-DESARROLLO.md).

## Seguridad y privacidad

- No usa internet ni envía datos a ningún lado.
- No pide permisos de administrador.
- Solo cambia el fondo con las imágenes que trae en su propia carpeta `Content`.
- Instancia única, preferencias validadas al cargar y guardadas de forma atómica, y errores registrados en un archivo local (`error.log`).

## Arquitectura

La solución está separada en tres capas. **Core** no conoce nada de Windows ni de WPF, así que la lógica de selección se puede probar y reutilizar sola; **Infrastructure** implementa sus interfaces con APIs de Windows; **App** es la interfaz (WPF con patrón MVVM) y arma todo en un único punto de composición (`MainWindow`).

```mermaid
flowchart LR
    App["<b>App</b><br/>WPF · MVVM<br/>vistas, widgets, bandeja"]
    Core["<b>Core</b><br/>modelos, interfaces,<br/>WallpaperSelector"]
    Infra["<b>Infrastructure</b><br/>wallpaper de Windows,<br/>preferencias JSON, registro"]
    App --> Core
    App --> Infra
    Infra --> Core
```

```
src/
  ProductivityWallpaper.App/             Interfaz (WPF, MVVM), splash, widgets y bandeja del sistema
  ProductivityWallpaper.Core/            Modelos y lógica de selección, sin dependencias de Windows
  ProductivityWallpaper.Infrastructure/  Wallpaper de Windows, preferencias, inicio con Windows
installer/                               Script de Inno Setup
.github/workflows/                       Compilación en cada push y publicación de Releases (instalador + portables)
```

**Algunas decisiones técnicas**

- **Instancia única** con un `Mutex` y aviso a la instancia abierta para que se muestre.
- **Preferencias guardadas de forma atómica** (archivo temporal + reemplazo), validadas al cargar.
- **Modo de rendimiento** que desactiva sombras y animaciones en caliente cambiando recursos de WPF.
- **Inicio con Windows** vía `HKCU\...\Run` con el argumento `--minimized`, sin permisos de administrador.
- **Widgets "pegados al escritorio"**: ventanas sin borde que siempre quedan debajo de las demás (interceptando `WM_WINDOWPOSCHANGING`), así nunca tapan otras apps.
- **CI/CD con GitHub Actions**: compila en cada push y, al crear una etiqueta `vX.Y.Z`, publica el instalador y los `.zip` con sus hashes SHA-256.

## Licencia

[MIT](LICENSE)
