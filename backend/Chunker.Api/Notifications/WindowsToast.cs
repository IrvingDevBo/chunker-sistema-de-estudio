using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Chunker.Api.Notifications;

/// <summary>
/// CONCEPTO (Fase 5.6c, D-28 resuelto): toast nativo de Windows SIN librería.
///
/// Decisión D-28: en vez de agregar una librería (CommunityToolkit.WinUI.
/// Notifications), se invoca la API WinRT de notificaciones a través de un
/// comando PowerShell. Cero dependencias nuevas — coherente con la regla del
/// proyecto de no meter librerías externas sin necesidad.
///
/// Cómo funciona: PowerShell puede cargar tipos WinRT
/// (Windows.UI.Notifications) y mostrar un ToastNotification usando el AppId
/// de PowerShell. Es la vía "sin librería" que permite a un proceso de fondo
/// (el BackgroundService, sin ventana) emitir una notificación del sistema.
///
/// Solo actúa en Windows; en otros SO no hace nada (guardado por OSPlatform).
/// </summary>
public static class WindowsToast
{
    public static void Mostrar(string titulo, string mensaje)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return;

        // XML del toast. Se escapan las comillas simples para PowerShell.
        var t = Escapar(titulo);
        var m = Escapar(mensaje);

        // Script que carga WinRT y muestra el toast bajo el AppId de PowerShell.
        var script =
            "[Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType=WindowsRuntime] > $null;" +
            "[Windows.UI.Notifications.ToastNotification, Windows.UI.Notifications, ContentType=WindowsRuntime] > $null;" +
            "[Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom, ContentType=WindowsRuntime] > $null;" +
            "$xml = [Windows.UI.Notifications.ToastNotificationManager]::GetTemplateContent([Windows.UI.Notifications.ToastTemplateType]::ToastText02);" +
            "$texts = $xml.GetElementsByTagName('text');" +
            $"$texts.Item(0).AppendChild($xml.CreateTextNode('{t}')) > $null;" +
            $"$texts.Item(1).AppendChild($xml.CreateTextNode('{m}')) > $null;" +
            "$toast = [Windows.UI.Notifications.ToastNotification]::new($xml);" +
            "$appId = '{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\\WindowsPowerShell\\v1.0\\powershell.exe';" +
            "[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($appId).Show($toast);";

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -NonInteractive -WindowStyle Hidden -Command \"{script}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            Process.Start(psi);
        }
        catch
        {
            // Si el toast falla (p. ej. PowerShell restringido), no se rompe el
            // servicio: el recordatorio simplemente no se ve esta vez.
        }
    }

    private static string Escapar(string s) => s.Replace("'", "''");
}
