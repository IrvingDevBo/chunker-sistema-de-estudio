using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de ESPECIFICACIÓN de TestingDatabaseGuard: el guard que impide que
/// una ejecución de verificación (entorno "Testing") apunte por error a la
/// base de datos REAL (C:\chunker) o a la de desarrollo por defecto
/// (chunker.db). Es una función PURA: no lee archivos ni variables de
/// entorno, solo interpreta la cadena de conexión y el nombre de entorno que
/// se le pasan.
/// </summary>
public class TestingDatabaseGuardTests
{
    // ---------- En entorno Testing: protege la base real y la de dev ----------

    [Theory]
    [InlineData(@"Data Source=C:\chunker\chunker.db")] // carpeta real de datos
    [InlineData(@"Data Source=C:\chunker\sub\chunker-test.db")] // cualquier archivo bajo C:\chunker es real
    [InlineData("Data Source=chunker.db")] // nombre de dev, ruta relativa
    [InlineData(@"Data Source=D:\otra\carpeta\chunker.db")] // nombre de dev, ruta absoluta en OTRA carpeta
    public void IsProtectedDatabase_Detecta_Base_Real_O_De_Dev_En_Testing(string connectionString)
    {
        Assert.True(TestingDatabaseGuard.IsProtectedDatabase(connectionString, "Testing"));
    }

    [Fact]
    public void IsProtectedDatabase_Acepta_Base_De_Test_Dedicada_En_Testing()
    {
        Assert.False(TestingDatabaseGuard.IsProtectedDatabase(
            "Data Source=chunker-test.db", "Testing"));
    }

    // ---------- Fuera de Testing: el guard NO interviene ----------

    [Theory]
    [InlineData(@"Data Source=C:\chunker\chunker.db", "Development")]
    [InlineData(@"Data Source=C:\chunker\chunker.db", "Production")]
    [InlineData("Data Source=chunker.db", null)]
    public void IsProtectedDatabase_No_Interviene_Fuera_De_Testing(
        string connectionString, string? environmentName)
    {
        Assert.False(TestingDatabaseGuard.IsProtectedDatabase(connectionString, environmentName));
    }

    // ---------- Casos borde: cadena de conexión ausente o malformada ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsProtectedDatabase_Cadena_Vacia_O_Nula_En_Testing_No_Es_Protegida(string? connectionString)
    {
        // Sin "Data Source" no hay ruta que proteger: no hay nada que
        // migrar/escribir, así que no es responsabilidad del guard.
        Assert.False(TestingDatabaseGuard.IsProtectedDatabase(connectionString, "Testing"));
    }

    [Theory]
    [InlineData("Pooling=true;Cache=Shared")] // sin segmento "Data Source"
    [InlineData("Data Source=;Pooling=true")] // "Data Source" presente pero sin valor
    public void IsProtectedDatabase_Sin_DataSource_Valido_No_Es_Protegida(string connectionString)
    {
        Assert.False(TestingDatabaseGuard.IsProtectedDatabase(connectionString, "Testing"));
    }

    // ---------- Casos borde: mayúsculas/minúsculas ----------

    [Theory]
    [InlineData("testing")]
    [InlineData("TESTING")]
    [InlineData("TeStInG")]
    public void IsProtectedDatabase_Nombre_De_Entorno_Testing_Es_Case_Insensitive(string environmentName)
    {
        Assert.True(TestingDatabaseGuard.IsProtectedDatabase(@"Data Source=C:\chunker\chunker.db", environmentName));
    }

    [Theory]
    [InlineData("Data Source=CHUNKER.DB")] // nombre de dev en mayúsculas
    [InlineData(@"Data Source=D:\otra\carpeta\Chunker.Db")] // mezcla de mayúsculas/minúsculas
    public void IsProtectedDatabase_Nombre_De_Archivo_Dev_Es_Case_Insensitive(string connectionString)
    {
        Assert.True(TestingDatabaseGuard.IsProtectedDatabase(connectionString, "Testing"));
    }

    // ---------- Casos borde: rutas y separadores ----------

    [Fact]
    public void IsProtectedDatabase_Separadores_Mixtos_Bajo_Carpeta_Real_Es_Protegida()
    {
        Assert.True(TestingDatabaseGuard.IsProtectedDatabase(
            "Data Source=C:/chunker/sub/chunker-test.db", "Testing"));
    }

    [Fact]
    public void IsProtectedDatabase_Carpeta_Real_Exacta_Sin_Archivo_Es_Protegida()
    {
        Assert.True(TestingDatabaseGuard.IsProtectedDatabase(@"Data Source=C:\chunker", "Testing"));
    }

    [Fact]
    public void IsProtectedDatabase_Carpeta_Con_Nombre_Parecido_No_Es_Protegida()
    {
        // "C:\chunkerXYZ" NO es "C:\chunker": el prefijo no debe confundirse
        // con un subdirectorio real (bug de prefijo sin el separador final).
        Assert.False(TestingDatabaseGuard.IsProtectedDatabase(
            @"Data Source=C:\chunkerXYZ\chunker-test.db", "Testing"));
    }

    // ---------- Casos borde: otras claves en la cadena de conexión ----------

    [Fact]
    public void IsProtectedDatabase_Con_Otras_Claves_Alrededor_Detecta_Base_De_Dev()
    {
        Assert.True(TestingDatabaseGuard.IsProtectedDatabase(
            "Foo=bar;Data Source=chunker.db;Pooling=true", "Testing"));
    }

    [Fact]
    public void IsProtectedDatabase_Con_Otras_Claves_Alrededor_Acepta_Base_De_Test()
    {
        Assert.False(TestingDatabaseGuard.IsProtectedDatabase(
            "Foo=bar;Data Source=chunker-test.db;Pooling=true", "Testing"));
    }
}
