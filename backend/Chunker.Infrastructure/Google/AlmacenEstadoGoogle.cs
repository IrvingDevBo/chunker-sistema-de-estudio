using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace Chunker.Infrastructure.Google;

/// <summary>
/// Guarda y lee el <see cref="EstadoGoogle"/> CIFRADO en un archivo (Fase 9.2).
///
/// CONCEPTO: ASP.NET Data Protection. Es la API de cifrado que ya trae el
/// framework — no hizo falta ninguna librería para esto. Se le pide un
/// "protector" con un propósito (una etiqueta que aísla este uso de cualquier
/// otro) y él se encarga de cifrar y descifrar con una clave que gestiona solo.
///
/// ⚠️ El PRD proponía DPAPI directo (`ProtectedData`), pero ESE TIPO NO VIENE en
/// .NET 10: exige un paquete NuGet aparte (comprobado compilando). Data
/// Protection consigue lo mismo sin añadir nada… y por debajo, en Windows,
/// termina protegiendo su propio llavero CON DPAPI (ver Program.cs). Se
/// configura a nivel de MÁQUINA a propósito: si fuera por usuario, un token
/// guardado desde el navegador con tu cuenta no lo podría leer el Servicio de
/// Windows, que corre como LocalSystem.
///
/// POR QUÉ UN ARCHIVO Y NO LA BASE DE DATOS: un refresh token es una llave de
/// tu cuenta de Google. Manteniéndolo fuera de chunker.db, ninguna copia de
/// seguridad ni traslado de la base arrastra esa credencial sin querer.
/// </summary>
public class AlmacenEstadoGoogle
{
    private const string Proposito = "Chunker.Google.v1";

    private readonly IDataProtector _protector;
    private readonly string _rutaArchivo;
    private readonly SemaphoreSlim _candado = new(1, 1);

    public AlmacenEstadoGoogle(IDataProtectionProvider proveedor, IOptions<GoogleSettings> settings)
    {
        _protector = proveedor.CreateProtector(Proposito);
        var carpeta = settings.Value.DatosPath;
        Directory.CreateDirectory(carpeta);
        _rutaArchivo = Path.Combine(carpeta, "google-estado.dat");
    }

    public async Task<EstadoGoogle> LeerAsync(CancellationToken ct = default)
    {
        if (!File.Exists(_rutaArchivo)) return new EstadoGoogle();

        await _candado.WaitAsync(ct);
        try
        {
            var cifrado = await File.ReadAllTextAsync(_rutaArchivo, ct);
            var json = _protector.Unprotect(cifrado);
            return JsonSerializer.Deserialize<EstadoGoogle>(json) ?? new EstadoGoogle();
        }
        catch (Exception)
        {
            // Archivo corrupto o cifrado con otras claves (p. ej. se movió la
            // carpeta de llaves): se trata como "no conectado" en vez de tumbar
            // la app. El usuario solo tiene que volver a pulsar Conectar.
            return new EstadoGoogle();
        }
        finally
        {
            _candado.Release();
        }
    }

    public async Task GuardarAsync(EstadoGoogle estado, CancellationToken ct = default)
    {
        await _candado.WaitAsync(ct);
        try
        {
            var json = JsonSerializer.Serialize(estado);
            await File.WriteAllTextAsync(_rutaArchivo, _protector.Protect(json), ct);
        }
        finally
        {
            _candado.Release();
        }
    }

    public Task BorrarAsync()
    {
        if (File.Exists(_rutaArchivo)) File.Delete(_rutaArchivo);
        return Task.CompletedTask;
    }
}
