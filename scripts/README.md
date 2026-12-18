# scripts/ — utilidades del modo "siempre encendido"

Estos scripts implementan la Fase 5.6 del PRD (unificar backend + frontend y correr Chunker como Servicio de Windows). **Colócalos en `<repo>/scripts/`** (crea la carpeta si no existe).

| Archivo | Qué hace | Cómo se ejecuta |
|---|---|---|
| `build-web.ps1` | Compila el frontend y lo copia a `backend/Chunker.Api/wwwroot/`. | `.\scripts\build-web.ps1` |
| `deploy.ps1` | build-web + `dotnet publish` + reinicia el servicio. | (admin) `.\scripts\deploy.ps1` |
| `iniciar-chunker.bat` | `sc start ChunkerApi`. | Doble clic (como admin) |
| `detener-chunker.bat` | `sc stop ChunkerApi`. | Doble clic (como admin) |
| `exportar-portafolio.ps1` | Genera la copia publicable en `..\Chunker-portafolio`: historial sin claves JWT y con el correo noreply como autor, y la verifica (incluye gitleaks si está instalado). No modifica este repo ni hace push. No es parte del modo "siempre encendido". | `.\scripts\exportar-portafolio.ps1` |

## Requisitos previos (una sola vez)

1. Ruta relativa de la API: axios con `baseURL: "/api"` + proxy de Vite (ver PRD 5.6a).
2. Backend configurado para servir estáticos (`UseDefaultFiles` / `UseStaticFiles` / `MapFallbackToFile`) y con `UseWindowsService()`.
3. Servicio registrado:
   ```powershell
   dotnet publish backend\Chunker.Api -c Release -o C:\chunker\publish
   sc create ChunkerApi binPath="C:\chunker\publish\Chunker.Api.exe" start=auto
   sc start ChunkerApi
   ```

## Nota importante

Como servicio, la ruta del SQLite debe ser **absoluta** (p. ej. `C:\chunker\chunker.db`) en la configuración; si es relativa, el servicio creará una base vacía en otra carpeta.
