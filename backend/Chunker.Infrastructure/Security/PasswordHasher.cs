using System.Security.Cryptography;
using Chunker.Application.Interfaces;

namespace Chunker.Infrastructure.Security;

/// <summary>
/// CONCEPTO: Hash seguro de contraseñas con PBKDF2 (SHA-256).
/// ¿Por qué no un hash simple (SHA-256 directo)? Porque los hash rápidos se
/// revientan por fuerza bruta con GPUs. PBKDF2 aplica el hash MILES de veces
/// (factor de trabajo) y usa un SALT aleatorio por usuario, de modo que:
///  - dos usuarios con la misma contraseña tienen hashes distintos,
///  - las "rainbow tables" precalculadas no sirven,
///  - cada intento de fuerza bruta cuesta 100.000 iteraciones.
/// Se eligió PBKDF2 (y no bcrypt/argon2) porque viene INCLUIDO en .NET
/// (System.Security.Cryptography) — cero dependencias externas.
/// Formato almacenado: "{iteraciones}.{salt-base64}.{hash-base64}", así el
/// verificador sabe con qué parámetros se creó cada hash (permite subir las
/// iteraciones en el futuro sin romper los hashes viejos).
/// </summary>
public class PasswordHasher : IPasswordHasher
{
    private const int Iterations = 100_000;
    private const int SaltSize = 16;  // bytes
    private const int KeySize = 32;   // bytes

    public string Hash(string password)
    {
        // Salt criptográficamente aleatorio, único por contraseña.
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] key = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);

        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    public bool Verify(string password, string passwordHash)
    {
        var parts = passwordHash.Split('.', 3);
        if (parts.Length != 3) return false;

        int iterations = int.Parse(parts[0]);
        byte[] salt = Convert.FromBase64String(parts[1]);
        byte[] expectedKey = Convert.FromBase64String(parts[2]);

        byte[] actualKey = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, iterations, HashAlgorithmName.SHA256, expectedKey.Length);

        // Comparación en TIEMPO CONSTANTE: una comparación normal (==) termina
        // antes al primer byte distinto, y ese delta de tiempo filtra
        // información (timing attack). FixedTimeEquals siempre tarda lo mismo.
        return CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
    }
}
