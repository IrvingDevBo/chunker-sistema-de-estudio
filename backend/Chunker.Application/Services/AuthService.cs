using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Auth;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

/// <summary>
/// CONCEPTO: Servicio de aplicación (caso de uso) + INYECCIÓN DE DEPENDENCIAS.
/// Todo lo que este servicio necesita (repositorio, hasher, generador JWT,
/// validadores, unit of work) llega por el CONSTRUCTOR: el servicio no hace
/// "new" de nada. El contenedor de DI de .NET (configurado en Program.cs)
/// resuelve el grafo completo. Beneficios: bajo acoplamiento, dependencias
/// explícitas y visibles, y tests triviales (se pasan dobles/fakes).
/// Nótese que TODO son interfaces: este archivo no sabe que existe EF Core,
/// SQLite ni Microsoft.IdentityModel.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenGenerator _tokens;
    private readonly IValidator<RegisterRequestDto> _registerValidator;
    private readonly IValidator<LoginRequestDto> _loginValidator;

    public AuthService(
        IUserRepository users,
        IUnitOfWork unitOfWork,
        IPasswordHasher hasher,
        IJwtTokenGenerator tokens,
        IValidator<RegisterRequestDto> registerValidator,
        IValidator<LoginRequestDto> loginValidator)
    {
        _users = users;
        _unitOfWork = unitOfWork;
        _hasher = hasher;
        _tokens = tokens;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken ct = default)
    {
        // CONCEPTO: async/await. Todas las operaciones de I/O (BD) son
        // asíncronas: el hilo no se bloquea esperando el disco, queda libre
        // para atender otras requests. "await" retoma cuando el I/O termina.
        await _registerValidator.ValidateAndThrowAsync(request, ct);

        var email = request.Email.Trim().ToLowerInvariant();

        if (await _users.EmailExistsAsync(email, ct))
            throw new ConflictException($"Ya existe una cuenta con el email '{email}'.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            // Jamás se persiste la contraseña: solo su hash PBKDF2 con salt.
            PasswordHash = _hasher.Hash(request.Password),
            Nombre = request.Nombre.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        await _users.AddAsync(user, ct);
        // Unit of Work: recién aquí se confirma la transacción contra SQLite.
        await _unitOfWork.SaveChangesAsync(ct);

        return new AuthResponseDto(_tokens.GenerateToken(user), user.Id, user.Email, user.Nombre);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken ct = default)
    {
        await _loginValidator.ValidateAndThrowAsync(request, ct);

        var user = await _users.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), ct);

        // Mensaje idéntico si el email no existe o la contraseña falla:
        // no se le regala a un atacante la pista de qué emails están registrados.
        if (user is null || !_hasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Email o contraseña incorrectos.");

        return new AuthResponseDto(_tokens.GenerateToken(user), user.Id, user.Email, user.Nombre);
    }
}
