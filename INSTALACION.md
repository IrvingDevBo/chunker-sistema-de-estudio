# 🛠️ Manual de instalación de Chunker en otra PC

> **Qué es este documento:** guía completa para llevar Chunker a una PC nueva, desde cero hasta dejarlo corriendo como Servicio de Windows ("siempre encendido"), incluyendo el traslado de tus datos.
>
> **Todos los comandos de aquí están verificados** — son exactamente los que funcionaron. Los errores de la sección final son **reales**: los encontramos montándolo, no son hipotéticos.
>
> **Tiempo estimado:** 15 min (solo desarrollo) · 30 min (con Servicio de Windows).

---

## 0. Decide qué modo quieres

| Modo | Para qué | Qué implica |
|---|---|---|
| **A. Desarrollo** | Programar, probar cambios | Dos procesos (backend `:5225` + Vite `:5173`). Se levanta a mano cada vez. |
| **B. Siempre encendido** | Usarlo a diario | Un proceso, Servicio de Windows en `:5225`. Arranca solo al encender la PC y los recordatorios suenan con la app cerrada. |

Puedes tener **los dos** en la misma PC (es lo normal: desarrollas en A, usas en B). Si solo vas a *usar* Chunker, salta a la Parte 2 tras hacer la Parte 1.

---

## Parte 1 — Requisitos y puesta en marcha (modo desarrollo)

### 1.1 Instalar requisitos previos

| Requisito | Cómo comprobarlo | Dónde conseguirlo |
|---|---|---|
| **SDK de .NET 10** | `dotnet --version` → `10.x` | https://dotnet.microsoft.com/download |
| **Node.js 20+** | `node --version` → `v20+` | https://nodejs.org |

```powershell
# Verificar todo de golpe
dotnet --version
node --version
npm --version
dotnet --list-sdks       # debe listar un 10.x
```

> ℹ️ No hace falta instalar SQLite: la base de datos es un archivo y el driver viene en el proyecto.

### 1.2 Copiar el proyecto

Copia la carpeta completa del proyecto a la PC nueva (por USB, red, o `git clone` si lo versionas). Ejemplo de destino: `F:\01 Sistemas\SistemaParaEstudiar`.

**No copies estas carpetas** (son artefactos y pesan; se regeneran solas):
```
frontend\node_modules\
frontend\dist\
backend\**\bin\
backend\**\obj\
backend\Chunker.Api\wwwroot\
```

### 1.3 Restaurar dependencias

```powershell
cd "F:\01 Sistemas\SistemaParaEstudiar"

# Backend: paquetes NuGet + herramienta local dotnet-ef
dotnet restore
dotnet tool restore

# Frontend: paquetes npm
cd frontend
npm install
cd ..
```

### 1.4 Compilar (verificación temprana)

```powershell
dotnet build Chunker.slnx
```
Debe terminar en `Compilación correcta. 0 Errores`.

> ℹ️ El archivo de solución es **`Chunker.slnx`** (formato nuevo del SDK 10), no `.sln`.

### 1.5 Levantar en modo desarrollo

Necesitas **dos terminales**:

```powershell
# Terminal 1 — backend (:5225). Crea/migra chunker.db automáticamente al arrancar.
cd "F:\01 Sistemas\SistemaParaEstudiar"
dotnet run --project backend\Chunker.Api --launch-profile http
```

```powershell
# Terminal 2 — frontend (:5173)
cd "F:\01 Sistemas\SistemaParaEstudiar\frontend"
npm run dev
```

Abre **http://localhost:5173** → crea tu cuenta y listo.

- Swagger (probar la API): **http://localhost:5225/swagger**
- La base vive en `backend\Chunker.Api\chunker.db`.

---

## Parte 2 — Modo "siempre encendido" (Servicio de Windows)

> Aquí el backend sirve **API + web** en un solo proceso y puerto (`:5225`), y arranca solo al encender la PC.

### 2.1 Abre PowerShell **como Administrador**
Menú inicio → "PowerShell" → clic derecho → **Ejecutar como administrador**.
Los comandos `sc.exe create/start/stop` **exigen** administrador.

### 2.2 Cierra lo que esté corriendo
Si tienes el backend de desarrollo abierto, ciérralo (`Ctrl+C`): el puerto `:5225` y la base deben estar libres.

### 2.3 Compilar la web dentro del backend

```powershell
cd "F:\01 Sistemas\SistemaParaEstudiar"
.\scripts\build-web.ps1
```
Compila el frontend y lo copia a `backend\Chunker.Api\wwwroot\`, que el backend servirá.

### 2.4 Publicar el backend

```powershell
dotnet publish backend\Chunker.Api -c Release -o C:\chunker\publish
```

### 2.5 ⚠️ Colocar la base de datos (PASO CRÍTICO)

El servicio usa una **ruta absoluta**: `C:\chunker\chunker.db` (definida en `appsettings.Production.json`).

```powershell
New-Item -ItemType Directory -Force C:\chunker | Out-Null

# Si TRAES datos de otra PC: copia tu chunker.db real
Copy-Item "F:\01 Sistemas\SistemaParaEstudiar\backend\Chunker.Api\chunker.db" C:\chunker\chunker.db -Force
```

- **¿Instalación nueva sin datos previos?** Salta el `Copy-Item`: el servicio creará la base vacía solo.
- **¿Traes datos?** El `Copy-Item` es obligatorio o verás la app vacía (tus datos seguirían a salvo en el origen, pero el servicio no los vería).
- **¿Traes datos desde otra PC?** Copia también `chunker.db-wal` y `chunker.db-shm` si existen, **con la app de origen detenida** (así SQLite consolida todo en el archivo principal).

### 2.6 Prueba el ejecutable ANTES de registrar el servicio

Este paso es el que más tiempo ahorra: si algo está mal, el error se ve aquí en claro.

```powershell
C:\chunker\publish\Chunker.Api.exe
```
- **Funciona**: verás logs y quedará escuchando. Abre **http://localhost:5225** → debe cargar Chunker con tus datos. Vuelve a la terminal y pulsa **`Ctrl+C`**.
- **Falla**: el error se imprime ahí mismo → ve a la sección de errores más abajo.

### 2.7 Registrar y arrancar el servicio

```powershell
sc.exe create ChunkerApi binPath= "C:\chunker\publish\Chunker.Api.exe" start= auto
sc.exe start ChunkerApi
```

> 🔴 **Ojo con la sintaxis** (dos trampas en una línea):
> - Es **`sc.exe`**, NO `sc` (en PowerShell `sc` es un alias de `Set-Content`).
> - Hay un **espacio después del `=`**: `binPath= "..."` y `start= auto`. Es la sintaxis que exige `sc.exe`.
> - Todo en **una sola línea** por comando.

`sc.exe start` debe responder con `STATE : 4 RUNNING`.

### 2.8 Verificar

Abre **http://localhost:5225**:
- Carga Chunker con tus materias.
- Abajo a la derecha, el indicador en verde: "servidor activo".

```powershell
sc.exe query ChunkerApi        # debe decir RUNNING
```

### 2.9 Accesos directos para el día a día

Crea accesos directos en el escritorio a:
- `F:\01 Sistemas\SistemaParaEstudiar\scripts\iniciar-chunker.bat` → enciende el servicio
- `F:\01 Sistemas\SistemaParaEstudiar\scripts\detener-chunker.bat` → lo apaga

En ambos: clic derecho → Propiedades → Avanzadas → **Ejecutar como administrador**.

> ℹ️ Estos `.bat` usan `sc` sin `.exe` y **funcionan** porque corren en cmd, donde `sc` sí es la herramienta real. El alias molesto solo existe en PowerShell.

---

## Parte 3 — Actualizar el servicio cuando cambie el código

```powershell
# PowerShell COMO ADMINISTRADOR
cd "F:\01 Sistemas\SistemaParaEstudiar"
.\scripts\deploy.ps1
```
Hace todo: compila la web → detiene el servicio → republica → reinicia el servicio.
Después, en el navegador pulsa **`Ctrl+F5`** (recarga forzada) para no ver la versión cacheada.

---

## Parte 4 — Trasladar tus datos entre PCs

Todo tu conocimiento vive en **un solo archivo**: `chunker.db`.

```powershell
# En la PC ORIGEN (con la app/servicio DETENIDO)
sc.exe stop ChunkerApi                    # si corre como servicio
Copy-Item C:\chunker\chunker.db D:\respaldo\chunker.db

# En la PC DESTINO (tras la Parte 1 y antes de arrancar el servicio)
Copy-Item D:\respaldo\chunker.db C:\chunker\chunker.db -Force
```

- **Siempre con la app detenida.** Copiar una base en uso puede dejar datos en los archivos `-wal`.
- Las **migraciones se aplican solas**: si la PC destino tiene una versión más nueva del código, al arrancar actualiza el esquema sin perder datos.
- **Respaldo recomendado:** copia periódica de `C:\chunker\chunker.db` a otra carpeta/nube. Es todo lo que necesitas para no perder nada.

---

## Parte 5 — (Opcional) Llevarte la memoria de Claude Code

> Solo aplica si desarrollas con **Claude Code**. Es una **comodidad, no un requisito**: sin esto el proyecto funciona igual.

### Qué es y dónde vive

Claude Code guarda notas del proyecto (qué es, en qué versión está, tus preferencias de trabajo) **fuera del repo**, en tu carpeta de usuario:

```
%USERPROFILE%\.claude\projects\F--01-Sistemas-SistemaParaEstudiar\
├── memory\                    ← ~10 KB — ESTO es lo único que vale la pena copiar
│   ├── MEMORY.md              ← índice; es lo que se carga en cada sesión nueva
│   ├── proyecto-chunker.md    ← estado del proyecto
│   └── forma-de-trabajo-irving.md  ← cómo trabajar contigo
├── <guid>.jsonl               ← transcripción de conversaciones (MB) — NO copiar
└── <guid>\                    ← temporales de sesión — NO copiar
```

- El nombre de la carpeta **se deriva de la ruta del proyecto**: `F:\01 Sistemas\SistemaParaEstudiar` → `F--01-Sistemas-SistemaParaEstudiar`.
- ⚠️ **La cuenta de Claude NO sincroniza esto.** Son archivos locales; usar la misma cuenta en otra PC no los trae. Hay que copiarlos a mano.

### Receta (robusta: no adivines el nombre de la carpeta)

```powershell
# 1) En la PC ORIGEN — respaldar solo la carpeta memory
Copy-Item "$env:USERPROFILE\.claude\projects\F--01-Sistemas-SistemaParaEstudiar\memory" `
          "D:\respaldo\memory-chunker" -Recurse -Force
```

**2) En la PC DESTINO**, abre Claude Code **una vez** en la carpeta del proyecto y sal. Eso crea la carpeta con el nombre correcto (así no tienes que deducir el slug).

```powershell
# 3) En la PC DESTINO — restaurar (sustituye <slug> por el nombre que se creó)
Copy-Item "D:\respaldo\memory-chunker\*" `
          "$env:USERPROFILE\.claude\projects\<slug>\memory\" -Recurse -Force
```

Abre Claude Code ahí: ya reconocerá el proyecto y tus preferencias.

### Avisos

- **Copia solo `memory\`.** El `.jsonl` son transcripciones de conversaciones (varios MB) y no aportan nada en la PC nueva.
- **Si el proyecto queda en otra ruta** (ej. `C:\Chunker`), el nombre de la carpeta cambia (`C--Chunker`). Por eso el paso 2: deja que se cree sola.
- Se usa `$env:USERPROFILE` porque **tu usuario de Windows puede llamarse distinto** en la otra PC.

### Si NO copias la memoria (perfectamente válido)

Abre el chat en la carpeta del proyecto y dile:

> Lee `ESTADO-DEL-SISTEMA.md` e `INVENTARIO-DOCUMENTOS.md`.

Con eso queda igual de informado, porque **esos documentos sí viajan con el repo**. Regla mental: **la memoria es un atajo; los documentos del repo son el seguro.**

---

## 🩺 Errores reales y cómo se solucionan

Todos estos nos pasaron de verdad durante la instalación.

### 1. `Set-Content : No se encuentra ningún parámetro de posición…` al crear el servicio
**Causa:** en PowerShell, `sc` es alias de `Set-Content`, no la herramienta de servicios.
**Solución:** usa `sc.exe` y respeta el espacio tras el `=`:
```powershell
sc.exe create ChunkerApi binPath= "C:\chunker\publish\Chunker.Api.exe" start= auto
```

### 2. `start=auto : El término 'start=auto' no se reconoce…`
**Causa:** el comando se partió en dos líneas al pegarlo.
**Solución:** pégalo en **una sola línea**.

### 3. "No se puede acceder a esta página" en `http://localhost:5225`
**Causa habitual:** el servicio no arrancó, o escucha en otro puerto.
**Diagnóstico:**
```powershell
sc.exe query ChunkerApi          # ¿RUNNING?
C:\chunker\publish\Chunker.Api.exe   # ejecútalo a mano: el error sale en pantalla
```
> Este bug ya está corregido en el código: el puerto se fija con `"Urls": "http://localhost:5225"` en `appsettings.json`, porque `launchSettings.json` (que lo definía) **es de desarrollo y no se publica** — sin eso, Kestrel usaría su puerto por defecto (`:5000`).

### 4. `System.InvalidOperationException: Falta la sección 'Jwt' en appsettings.json`
**Causa:** la app buscaba la configuración en el *directorio de trabajo* (para un servicio es `C:\Windows\System32`), no junto al `.exe`.
**Solución:** ya corregido con `ContentRootPath = AppContext.BaseDirectory` en `Program.cs`. Si lo ves, es que estás ejecutando una versión vieja → vuelve a publicar (paso 2.4).

### 5. La app carga pero **está vacía** (sin tus materias)
**Causa:** falta el paso 2.5 (copiar `chunker.db`), o la ruta del SQLite es relativa y el servicio creó una base nueva en otra carpeta.
**Solución:**
```powershell
sc.exe stop ChunkerApi
Copy-Item <origen>\chunker.db C:\chunker\chunker.db -Force
sc.exe start ChunkerApi
```
Comprueba que `appsettings.Production.json` (en `C:\chunker\publish\`) diga `"Data Source=C:\\chunker\\chunker.db"`.

### 6. `Failed to bind to address http://127.0.0.1:5225: address already in use`
**Causa:** ya hay algo en `:5225` (normalmente el servicio corriendo y además el backend de desarrollo).
**Solución:** detén uno de los dos.
```powershell
sc.exe stop ChunkerApi                              # libera el puerto
netstat -ano | findstr :5225                        # ver qué proceso lo ocupa
```
Si quieres desarrollar **sin** detener el servicio, arranca el backend de desarrollo en otro puerto:
```powershell
dotnet run --project backend\Chunker.Api --no-launch-profile -- --urls http://localhost:5226
```

### 7. `[SC] OpenService ERROR 5: Acceso denegado`
**Causa:** PowerShell no está en modo administrador.
**Solución:** ciérralo y ábrelo con **Ejecutar como administrador**.

### 8. `El archivo está siendo usado por otro proceso` al publicar
**Causa:** el servicio no soltó los archivos aún.
**Solución:**
```powershell
sc.exe stop ChunkerApi
Start-Sleep 5
.\scripts\deploy.ps1
```
> Lo mismo aplica en desarrollo: **`dotnet build` falla si el backend está corriendo**. Deténlo antes de compilar.

### 9. Actualizas el código pero la web se ve igual (falta un botón nuevo)
**Causa:** el navegador cachea el `index.html` viejo, que apunta al JavaScript anterior.
**Solución:** **`Ctrl + F5`** (recarga forzada) en la página.

### 10. `dotnet ef` no se reconoce
**Causa:** falta restaurar la herramienta local.
**Solución:**
```powershell
cd "F:\01 Sistemas\SistemaParaEstudiar"
dotnet tool restore
```

### 11. Avisos `NU1903: … tiene una vulnerabilidad de gravedad alta conocida`
**Causa:** NuGet audita dependencias transitivas.
**Solución:** ya están fijadas las versiones parcheadas en el proyecto. Si aparece un aviso nuevo, se resuelve añadiendo una referencia directa a la versión corregida.

### 12. El dictado por voz no funciona
**Causa:** el navegador no soporta la Web Speech API (Firefox) o falta permiso de micrófono.
**Solución:** usa **Chrome o Edge** y acepta el permiso. Siempre puedes escribir la nota a mano (el sistema no depende del dictado).

### 13. Los recordatorios no suenan con la app cerrada
**Causa:** estás en modo desarrollo (el aviso lo lanza el navegador).
**Solución:** monta el modo "siempre encendido" (Parte 2). Con el servicio corriendo, el aviso llega como notificación de Windows aunque Chunker esté cerrado.

---

## 🧹 Desinstalar / volver atrás

```powershell
# PowerShell COMO ADMINISTRADOR
sc.exe stop ChunkerApi
sc.exe delete ChunkerApi
```
Esto quita el servicio y te deja el modo desarrollo intacto.

- Para borrarlo del todo: elimina `C:\chunker\` (⚠️ **ahí está tu base de datos** — respáldala antes) y la carpeta del proyecto.
- Nada de esto toca el registro de Windows más allá del servicio.

---

## ✅ Checklist rápido

**Modo desarrollo**
- [ ] `dotnet --version` → 10.x · `node --version` → 20+
- [ ] `dotnet restore` · `dotnet tool restore` · `npm install` (en `frontend`)
- [ ] `dotnet build Chunker.slnx` → 0 errores
- [ ] Backend `--launch-profile http` + `npm run dev` → **http://localhost:5173**

**Modo siempre encendido**
- [ ] PowerShell **como administrador**
- [ ] `.\scripts\build-web.ps1`
- [ ] `dotnet publish backend\Chunker.Api -c Release -o C:\chunker\publish`
- [ ] Copiar `chunker.db` a `C:\chunker\` (si traes datos)
- [ ] Probar `C:\chunker\publish\Chunker.Api.exe` a mano → `Ctrl+C`
- [ ] `sc.exe create ChunkerApi binPath= "C:\chunker\publish\Chunker.Api.exe" start= auto`
- [ ] `sc.exe start ChunkerApi` → `RUNNING`
- [ ] **http://localhost:5225** carga con tus datos
- [ ] Accesos directos a `iniciar-chunker.bat` / `detener-chunker.bat` (como admin)

**Traslado desde otra PC (si aplica)**
- [ ] `chunker.db` copiada **con la app de origen detenida** (incluidos `-wal`/`-shm` si existían)
- [ ] (Opcional) Carpeta `memory\` de Claude Code copiada — Parte 5

---

# Parte 6 — (Opcional) Conectar Google Calendar (Fase 9)

Todo lo demás de Chunker funciona sin esto. Si no configuras las credenciales, Ajustes
simplemente dirá "integración no configurada" y el arranque **no** se rompe.

> **Qué hace:** manda tus repasos de los próximos 14 días a un calendario nuevo llamado
> **"Chunker"** en tu Google Calendar, como eventos **de día completo y tentativos**.
> Es **una sola vía**: Chunker escribe en SU calendario y **nunca lee el tuyo**.

## 6.1 Crear las credenciales en Google Cloud (una vez)

1. Entra en <https://console.cloud.google.com/> y crea un proyecto (nombre libre, p. ej. "Chunker").
2. **APIs y servicios → Biblioteca** → busca **Google Calendar API** → **Habilitar**.
3. **APIs y servicios → Pantalla de consentimiento de OAuth**:
   - Tipo de usuario: **Externo**.
   - Rellena nombre de la app, tu correo de asistencia y el de contacto.
   - En **Permisos/Scopes** no hace falta añadir nada a mano (los pide la app).
   - ⚠️ **PASO IMPORTANTE — Estado de publicación:** pulsa **PUBLICAR APLICACIÓN**
     para dejarla **"En producción"**.
     **Por qué:** si la dejas en *Testing*, Google **caduca el token cada 7 días** y
     tendrías que reconectar cada semana. Publicada (aunque salga como *no verificada*)
     el token no caduca por ese motivo. Como es tu propia cuenta y tu propia app, no
     necesitas la verificación de Google: al conectar verás una pantalla de aviso y
     entras con **Configuración avanzada → Ir a (no seguro)**.
4. **APIs y servicios → Credenciales → Crear credenciales → ID de cliente de OAuth**:
   - Tipo: **Aplicación web**.
   - **URI de redirección autorizado** (exactamente, sin barra final):
     ```
     http://localhost:5225/api/google/callback
     ```
   - Guarda y copia el **ID de cliente** y el **Secreto de cliente**.

## 6.2 Poner las credenciales en Chunker (fuera del repositorio)

**Para el Servicio de Windows** — edita `C:\chunker\publish\appsettings.Production.json`
y añade la sección `Google` (el archivo ya tiene la de `ConnectionStrings`):

```json
{
  "ConnectionStrings": { "Default": "Data Source=C:\\chunker\\chunker.db" },
  "Google": {
    "ClientId": "TU-ID.apps.googleusercontent.com",
    "ClientSecret": "TU-SECRETO"
  }
}
```

**Para desarrollo** — sin tocar ningún archivo del repo:
```powershell
cd backend\Chunker.Api
dotnet user-secrets init
dotnet user-secrets set "Google:ClientId" "TU-ID.apps.googleusercontent.com"
dotnet user-secrets set "Google:ClientSecret" "TU-SECRETO"
```

> ⚠️ **Nunca** pongas estas credenciales en `appsettings.json` (ese sí se versiona).
> En el repo solo hay `appsettings.example.json` con placeholders.

Reinicia el servicio para que las lea:
```powershell
sc.exe stop ChunkerApi
sc.exe start ChunkerApi
```

## 6.3 Conectar y usar

1. Abre **⚙️ Ajustes** → sección **📅 Google Calendar** → **Conectar Google Calendar**.
2. Elige tu cuenta. Si sale "Google no ha verificado esta app": **Configuración avanzada
   → Ir a Chunker (no seguro)**. Es tu propia app.
3. Vuelves a Ajustes y debe decir **"Conectado como tu@correo"**. En Google Calendar
   aparecerá un calendario nuevo llamado **Chunker**.
4. Pulsa **📤 Enviar repasos a Google Calendar** → verás *"N creados, M actualizados,
   K borrados"*. Repetirlo no duplica nada.
5. (Opcional) Marca la casilla del **envío automático** una vez al día. Requiere el modo
   "siempre encendido"; por defecto está **apagada**.

## 6.4 Qué esperar (y qué no)

- Los eventos son **de día completo** y **tentativos**: son sugerencias de *qué día*
  toca repasar. La hora la decides tú moviéndolos a un bloque.
- Si repasas una tarjeta, su fecha cambia: al reenviar, **el evento se mueve o se borra**.
- **Desconectar** revoca el permiso en Google y borra el token local. Los eventos ya
  creados **se quedan** en tu calendario (bórralos a mano si quieres).
- El refresh token se guarda **cifrado** en `C:\chunker\google-estado.dat`, nunca dentro
  de `chunker.db`. Las claves de cifrado están en `C:\chunker\keys`.
  ⚠️ **Si borras esa carpeta o mueves Chunker a otra PC**, el token deja de poder
  descifrarse: solo hay que volver a pulsar **Conectar**.

### Errores probables
| Síntoma | Causa y arreglo |
|---|---|
| `redirect_uri_mismatch` al conectar | La URI en Google Cloud no coincide **exactamente**. Debe ser `http://localhost:5225/api/google/callback`, sin barra final. |
| Vuelve a Ajustes con "No se pudo completar la conexión" | El intento caducó (más de 15 min) o se recargó a medias. Pulsa Conectar otra vez. |
| Te pide reconectar cada semana | La app quedó en *Testing*. Publícala (paso 6.1.3). |
| "No hay una cuenta de Google conectada" al enviar | Estás configurado pero sin conectar: pulsa Conectar. |
