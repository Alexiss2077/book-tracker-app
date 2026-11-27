using System.Security.Claims;
using BookTracker.Web.Data;
using BookTracker.Web.Models;
using BookTracker.Web.Models.Security;
using Microsoft.EntityFrameworkCore;
using OtpNet;

namespace BookTracker.Web.Services;

public sealed record AuthResult(
    bool Succeeded,
    bool RequiresTwoFactor,
    long? UserId,
    string? ErrorMessage,
    ClaimsPrincipal? Principal);

public sealed record OperationResult(bool Succeeded, string Message);

public interface ISecurityService
{
    Task<(string Version, string Content)> GetActivePrivacyNoticeAsync(CancellationToken cancellationToken = default);
    Task<OperationResult> ValidatePasswordPolicyAsync(long? roleId, string password, CancellationToken cancellationToken = default);
    Task<OperationResult> RegisterAsync(RegisterViewModel model, string ipAddress, CancellationToken cancellationToken = default);
    Task<AuthResult> AuthenticatePasswordAsync(string loginIdentifier, string password, string ipAddress, string userAgent, CancellationToken cancellationToken = default);
    Task<AuthResult> CompleteTwoFactorAsync(long userId, string code, string ipAddress, string userAgent, CancellationToken cancellationToken = default);
    Task<Enable2faViewModel> BeginTwoFactorEnrollmentAsync(long userId, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, string Message, IReadOnlyList<string> BackupCodes)> ConfirmTwoFactorEnrollmentAsync(
        long userId, string secretBase32, string verificationCode, CancellationToken cancellationToken = default);
    Task<OperationResult> RequestPasswordRecoveryAsync(string email, CancellationToken cancellationToken = default);
    Task<OperationResult> ResetPasswordAsync(string rawToken, string newPassword, CancellationToken cancellationToken = default);
    Task LogoutAsync(long userId, string? sessionHash, CancellationToken cancellationToken = default);
    Task<bool> IsSessionValidAsync(long userId, string sessionHash, CancellationToken cancellationToken = default);
    Task<int> SeedDemoPasswordsAsync(string demoPassword, CancellationToken cancellationToken = default);
}

public sealed class SecurityService : ISecurityService
{
    public const string GenericLoginError = "Credenciales inválidas o cuenta bloqueada temporalmente.";
    private const long DefaultReaderRoleId = 6L;
    private const int DefaultLockoutMinutes = 15;

    private readonly BookTrackerContext _db;
    private readonly ICryptoService _crypto;
    private readonly IClock _clock;
    private readonly HotSwapEpochProvider _epochProvider;
    private readonly ISimulatedEmailService _emailService;
    private readonly ILogger<SecurityService> _logger;

    public SecurityService(
        BookTrackerContext db,
        ICryptoService crypto,
        IClock clock,
        HotSwapEpochProvider epochProvider,
        ISimulatedEmailService emailService,
        ILogger<SecurityService> logger)
    {
        _db = db;
        _crypto = crypto;
        _clock = clock;
        _epochProvider = epochProvider;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<(string Version, string Content)> GetActivePrivacyNoticeAsync(CancellationToken cancellationToken = default)
    {
        var active = await _db.VersionAvisoPrivacidad
            .OrderByDescending(v => v.EsVigente)
            .ThenByDescending(v => v.IdVersionAvisoPrivacidad)
            .FirstOrDefaultAsync(cancellationToken);

        return active is null
            ? ("2.0", "Aviso de Privacidad Integral Book Tracker conforme a la LFPDPPP y Art. 16 Constitucional.")
            : (active.NumeroVersion, active.ContenidoLegal);
    }

    public async Task<OperationResult> ValidatePasswordPolicyAsync(long? roleId, string password, CancellationToken cancellationToken = default)
    {
        var policy = await _db.PoliticaContrasena
            .Where(p => roleId == null || p.IdRol == roleId.Value)
            .OrderByDescending(p => p.LongitudMinima)
            .FirstOrDefaultAsync(cancellationToken);

        var minLen = policy?.LongitudMinima ?? 12;
        var reqUpper = policy?.RequiereMayuscula ?? true;
        var reqNum = policy?.RequiereNumero ?? true;
        var reqSym = policy?.RequiereSimbolo ?? false;

        if (string.IsNullOrEmpty(password) || password.Length < minLen)
        {
            return new OperationResult(false, $"La contraseña debe tener al menos {minLen} caracteres.");
        }

        if (reqUpper && !password.Any(char.IsUpper))
        {
            return new OperationResult(false, "La contraseña debe incluir al menos una letra mayúscula.");
        }

        if (reqNum && !password.Any(char.IsDigit))
        {
            return new OperationResult(false, "La contraseña debe incluir al menos un dígito numérico.");
        }

        if (reqSym && !password.Any(c => !char.IsLetterOrDigit(c)))
        {
            return new OperationResult(false, "La contraseña debe incluir al menos un símbolo especial.");
        }

        return new OperationResult(true, "OK");
    }

    public async Task<OperationResult> RegisterAsync(RegisterViewModel model, string ipAddress, CancellationToken cancellationToken = default)
    {
        if (!model.AceptaAvisoPrivacidad || !model.AceptaEula)
        {
            return new OperationResult(false, "Debes aceptar expresamente el Aviso de Privacidad Integral y el EULA para continuar.");
        }

        var policyResult = await ValidatePasswordPolicyAsync(DefaultReaderRoleId, model.Contrasena, cancellationToken);
        if (!policyResult.Succeeded)
        {
            return policyResult;
        }

        var normalizedUser = model.NombreUsuario.Trim();
        var normalizedEmail = model.Correo.Trim().ToLowerInvariant();

        var exists = await _db.Usuario
            .IgnoreQueryFilters()
            .AnyAsync(u => u.NombreUsuario == normalizedUser || u.Correo.ToLower() == normalizedEmail, cancellationToken);

        if (exists)
        {
            return new OperationResult(false, "El nombre de usuario o el correo electrónico ya se encuentran registrados.");
        }

        var activeNotice = await _db.VersionAvisoPrivacidad
            .Where(v => v.EsVigente)
            .OrderByDescending(v => v.IdVersionAvisoPrivacidad)
            .FirstOrDefaultAsync(cancellationToken)
            ?? await _db.VersionAvisoPrivacidad.OrderByDescending(v => v.IdVersionAvisoPrivacidad).FirstAsync(cancellationToken);

        var defaultLanguage = await _db.Idioma.OrderBy(i => i.IdIdioma).FirstAsync(cancellationToken);
        var readerRole = await _db.Rol.FirstOrDefaultAsync(r => r.CodigoRol == "LECTOR_ESTANDAR", cancellationToken)
            ?? await _db.Rol.OrderBy(r => r.IdRol).FirstAsync(cancellationToken);

        var utcNow = _clock.UtcNow;
        var hash = _crypto.HashArgon2id(model.Contrasena);

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var usuario = new Usuario
        {
            NombreUsuario = normalizedUser,
            Correo = normalizedEmail,
            CorreoConfirmado = true,
            Descripcion = "Cuenta registrada con consentimiento clickwrap"
        };
        _db.Usuario.Add(usuario);
        await _db.SaveChangesAsync(cancellationToken);

        _db.PerfilUsuario.Add(new PerfilUsuario
        {
            IdUsuario = usuario.IdUsuario,
            Nombre = model.Nombre.Trim(),
            ApellidoPaterno = model.ApellidoPaterno.Trim(),
            ApellidoMaterno = string.IsNullOrWhiteSpace(model.ApellidoMaterno) ? null : model.ApellidoMaterno.Trim()
        });

        _db.CredencialUsuario.Add(new CredencialUsuario
        {
            IdUsuario = usuario.IdUsuario,
            HashContrasena = hash,
            AlgoritmoHash = "argon2id",
            CostoHash = 12,
            FechaUltimoCambio = utcNow,
            RequiereCambio = false
        });

        _db.HistorialCredencial.Add(new HistorialCredencial
        {
            IdUsuario = usuario.IdUsuario,
            HashAnterior = hash,
            AlgoritmoHash = "argon2id",
            FechaRegistro = utcNow
        });

        _db.PreferenciaUsuario.Add(new PreferenciaUsuario
        {
            IdUsuario = usuario.IdUsuario,
            IdIdioma = defaultLanguage.IdIdioma,
            ZonaHoraria = "UTC",
            TemaVisual = "CLARO",
            VisibilidadPerfil = "PUBLICO"
        });

        _db.UsuarioRol.Add(new UsuarioRol
        {
            IdUsuario = usuario.IdUsuario,
            IdRol = readerRole.IdRol,
            FechaAsignacion = utcNow
        });

        _db.ConsentimientoPrivacidad.Add(new ConsentimientoPrivacidad
        {
            IdUsuario = usuario.IdUsuario,
            IdVersionAvisoPrivacidad = activeNotice.IdVersionAvisoPrivacidad,
            FechaAceptacion = utcNow,
            IpAceptacion = NormalizeIp(ipAddress),
            Descripcion = $"Aceptación expresa Aviso v{activeNotice.NumeroVersion} y EULA"
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return new OperationResult(true, "Cuenta registrada exitosamente con consentimiento de privacidad.");
    }

    public async Task<AuthResult> AuthenticatePasswordAsync(
        string loginIdentifier,
        string password,
        string ipAddress,
        string userAgent,
        CancellationToken cancellationToken = default)
    {
        var utcNow = _clock.UtcNow;
        var identifier = loginIdentifier.Trim();
        var identifierLower = identifier.ToLowerInvariant();
        var ip = NormalizeIp(ipAddress);

        var user = await _db.Usuario
            .FirstOrDefaultAsync(u =>
                u.NombreUsuario.ToLower() == identifierLower ||
                u.Correo.ToLower() == identifierLower,
                cancellationToken);

        if (user is null)
        {
            // Igualar tiempos ante usuario inexistente (anti-enumeración)
            _crypto.VerifyPassword(_crypto.DummyArgon2Hash, password, out _);
            await RecordAccessLogAsync(null, null, Truncate(identifier, 150), ip, "FALLIDO", "CREDENCIALES_INVALIDAS", utcNow, cancellationToken);
            return new AuthResult(false, false, null, GenericLoginError, null);
        }

        // Verificar si existe bloqueo activo
        var isLocked = await HasActiveLockoutAsync(user.IdUsuario, utcNow, cancellationToken);
        if (isLocked)
        {
            _crypto.VerifyPassword(_crypto.DummyArgon2Hash, password, out _);
            await RecordAccessLogAsync(user.IdUsuario, null, user.Correo, ip, "BLOQUEADO", "CUENTA_BLOQUEADA", utcNow, cancellationToken);
            return new AuthResult(false, false, user.IdUsuario, GenericLoginError, null);
        }

        var cred = await _db.CredencialUsuario
            .FirstOrDefaultAsync(c => c.IdUsuario == user.IdUsuario, cancellationToken);

        if (cred is null)
        {
            _crypto.VerifyPassword(_crypto.DummyArgon2Hash, password, out _);
            await RecordAccessLogAsync(user.IdUsuario, null, user.Correo, ip, "FALLIDO", "CREDENCIAL_NO_DISPONIBLE", utcNow, cancellationToken);
            return new AuthResult(false, false, user.IdUsuario, GenericLoginError, null);
        }

        var passwordOk = _crypto.VerifyPassword(cred.HashContrasena, password, out var needsRehash);
        if (!passwordOk)
        {
            await RecordAccessLogAsync(user.IdUsuario, null, user.Correo, ip, "FALLIDO", "CONTRASENA_INCORRECTA", utcNow, cancellationToken);
            await EvaluateAndApplyLockoutAsync(user.IdUsuario, utcNow, cancellationToken);
            return new AuthResult(false, false, user.IdUsuario, GenericLoginError, null);
        }

        // Rehash transparente si provenía de bcrypt o parámetros débiles
        if (needsRehash)
        {
            var newHash = _crypto.HashArgon2id(password);
            _db.HistorialCredencial.Add(new HistorialCredencial
            {
                IdUsuario = user.IdUsuario,
                HashAnterior = cred.HashContrasena,
                AlgoritmoHash = cred.AlgoritmoHash,
                FechaRegistro = utcNow
            });
            cred.HashContrasena = newHash;
            cred.AlgoritmoHash = "argon2id";
            cred.CostoHash = 12;
            cred.FechaUltimoCambio = utcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }

        // Verificar si tiene 2FA TOTP real configurado
        var activeTotp = await _db.Metodo2fa
            .FirstOrDefaultAsync(m =>
                m.IdUsuario == user.IdUsuario &&
                m.Confirmado &&
                m.TipoMetodo == "TOTP" &&
                m.SecretoCifrado.StartsWith("aes256gcm:v1:"),
                cancellationToken);

        if (activeTotp is not null)
        {
            return new AuthResult(true, true, user.IdUsuario, null, null);
        }

        var principal = await IssueSessionPrincipalAsync(user, ip, userAgent, utcNow, cancellationToken);
        return new AuthResult(true, false, user.IdUsuario, null, principal);
    }

    public async Task<Enable2faViewModel> BeginTwoFactorEnrollmentAsync(long userId, CancellationToken cancellationToken = default)
    {
        var user = await _db.Usuario.FirstAsync(u => u.IdUsuario == userId, cancellationToken);
        var existing = await _db.Metodo2fa.AnyAsync(
            m => m.IdUsuario == userId && m.Confirmado && m.TipoMetodo == "TOTP" && m.SecretoCifrado.StartsWith("aes256gcm:v1:"),
            cancellationToken);

        var keyBytes = KeyGeneration.GenerateRandomKey(20);
        var base32Secret = Base32Encoding.ToString(keyBytes);
        var uri = $"otpauth://totp/BookTracker:{Uri.EscapeDataString(user.Correo)}?secret={base32Secret}&issuer=BookTracker&digits=6";

        return new Enable2faViewModel
        {
            SecretBase32 = base32Secret,
            OtpAuthUri = uri,
            IsEnabled = existing
        };
    }

    public async Task<(bool Succeeded, string Message, IReadOnlyList<string> BackupCodes)> ConfirmTwoFactorEnrollmentAsync(
        long userId,
        string secretBase32,
        string verificationCode,
        CancellationToken cancellationToken = default)
    {
        byte[] secretBytes;
        try
        {
            secretBytes = Base32Encoding.ToBytes(secretBase32.Trim());
        }
        catch
        {
            return (false, "Secreto TOTP inválido.", []);
        }

        var totp = new Totp(secretBytes);
        if (!totp.VerifyTotp(verificationCode.Trim(), out _, VerificationWindow.RfcSpecifiedNetworkDelay))
        {
            return (false, "El código TOTP de verificación es incorrecto.", []);
        }

        var utcNow = _clock.UtcNow;
        var encryptedSecret = _crypto.EncryptTotpSecret(secretBase32.Trim());

        var previousMethods = await _db.Metodo2fa
            .Where(m => m.IdUsuario == userId && m.TipoMetodo == "TOTP")
            .ToListAsync(cancellationToken);
        foreach (var prev in previousMethods)
        {
            _db.Metodo2fa.Remove(prev);
        }

        var metodo = new Metodo2fa
        {
            IdUsuario = userId,
            TipoMetodo = "TOTP",
            SecretoCifrado = encryptedSecret,
            Confirmado = true,
            FechaActivacion = utcNow
        };
        _db.Metodo2fa.Add(metodo);
        await _db.SaveChangesAsync(cancellationToken);

        var plainBackupCodes = new List<string>(8);
        for (var i = 0; i < 8; i++)
        {
            var code = _crypto.GenerateSecureToken(6).ToUpperInvariant()[..8];
            plainBackupCodes.Add(code);
            _db.CodigoRespaldo2fa.Add(new CodigoRespaldo2fa
            {
                IdMetodo2fa = metodo.IdMetodo2fa,
                HashCodigo = _crypto.ComputeSha256Hex(code),
                Usado = false
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        return (true, "Autenticación en dos pasos (TOTP) activada correctamente.", plainBackupCodes);
    }

    public async Task<AuthResult> CompleteTwoFactorAsync(
        long userId,
        string code,
        string ipAddress,
        string userAgent,
        CancellationToken cancellationToken = default)
    {
        var utcNow = _clock.UtcNow;
        var ip = NormalizeIp(ipAddress);
        var user = await _db.Usuario.FirstOrDefaultAsync(u => u.IdUsuario == userId, cancellationToken);
        if (user is null)
        {
            return new AuthResult(false, false, null, GenericLoginError, null);
        }

        var metodo = await _db.Metodo2fa
            .FirstOrDefaultAsync(m =>
                m.IdUsuario == userId &&
                m.Confirmado &&
                m.TipoMetodo == "TOTP" &&
                m.SecretoCifrado.StartsWith("aes256gcm:v1:"),
                cancellationToken);

        if (metodo is null || !_crypto.TryDecryptTotpSecret(metodo.SecretoCifrado, out var secretBase32))
        {
            return new AuthResult(false, false, userId, "Método 2FA no disponible.", null);
        }

        var cleanCode = code.Trim();
        var totp = new Totp(Base32Encoding.ToBytes(secretBase32));
        var validTotp = totp.VerifyTotp(cleanCode, out _, VerificationWindow.RfcSpecifiedNetworkDelay);

        if (!validTotp)
        {
            var codeHash = _crypto.ComputeSha256Hex(cleanCode.ToUpperInvariant());
            var backup = await _db.CodigoRespaldo2fa
                .FirstOrDefaultAsync(b => b.IdMetodo2fa == metodo.IdMetodo2fa && !b.Usado && b.HashCodigo == codeHash, cancellationToken);

            if (backup is null)
            {
                await RecordAccessLogAsync(userId, null, user.Correo, ip, "FALLIDO", "2FA_INVALIDO", utcNow, cancellationToken);
                return new AuthResult(false, false, userId, "Código 2FA o código de respaldo inválido.", null);
            }

            backup.Usado = true;
            backup.FechaUso = utcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }

        var principal = await IssueSessionPrincipalAsync(user, ip, userAgent, utcNow, cancellationToken);
        return new AuthResult(true, false, user.IdUsuario, null, principal);
    }

    public async Task<OperationResult> RequestPasswordRecoveryAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await _db.Usuario.FirstOrDefaultAsync(u => u.Correo.ToLower() == normalized, cancellationToken);
        if (user is not null)
        {
            var utcNow = _clock.UtcNow;
            var rawToken = _crypto.GenerateSecureToken(32);
            var tokenHash = _crypto.ComputeSha256Hex(rawToken);

            _db.TokenRecuperacion.Add(new TokenRecuperacion
            {
                IdUsuario = user.IdUsuario,
                HashToken = tokenHash,
                FechaExpiracion = utcNow.AddMinutes(30)
            });
            await _db.SaveChangesAsync(cancellationToken);

            await _emailService.SendAsync(
                user.Correo,
                "Recuperación de contraseña — Book Tracker",
                $"Token de recuperación (válido 30 minutos): {rawToken}",
                cancellationToken);
        }

        return new OperationResult(true, "Si el correo electrónico está registrado, enviaremos instrucciones de recuperación.");
    }

    public async Task<OperationResult> ResetPasswordAsync(string rawToken, string newPassword, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return new OperationResult(false, "Token de recuperación inválido o expirado.");
        }

        var utcNow = _clock.UtcNow;
        var tokenHash = _crypto.ComputeSha256Hex(rawToken.Trim());

        var tokenRow = await _db.TokenRecuperacion
            .FirstOrDefaultAsync(t => t.HashToken == tokenHash && t.FechaUso == null && t.FechaExpiracion > utcNow, cancellationToken);

        if (tokenRow is null)
        {
            return new OperationResult(false, "Token de recuperación inválido o expirado.");
        }

        var roleId = await _db.UsuarioRol
            .Where(ur => ur.IdUsuario == tokenRow.IdUsuario && (ur.FechaExpiracion == null || ur.FechaExpiracion > utcNow))
            .Select(ur => (long?)ur.IdRol)
            .FirstOrDefaultAsync(cancellationToken);

        var policyResult = await ValidatePasswordPolicyAsync(roleId, newPassword, cancellationToken);
        if (!policyResult.Succeeded)
        {
            return policyResult;
        }

        // Prohibir reutilización de contraseñas previas (historial_credencial)
        var history = await _db.HistorialCredencial
            .Where(h => h.IdUsuario == tokenRow.IdUsuario)
            .Select(h => h.HashAnterior)
            .ToListAsync(cancellationToken);

        var cred = await _db.CredencialUsuario
            .FirstOrDefaultAsync(c => c.IdUsuario == tokenRow.IdUsuario, cancellationToken);

        if (cred is not null && _crypto.VerifyPassword(cred.HashContrasena, newPassword, out _))
        {
            return new OperationResult(false, "No puedes reutilizar tu contraseña actual o contraseñas anteriores.");
        }

        foreach (var prevHash in history)
        {
            if (_crypto.VerifyPassword(prevHash, newPassword, out _))
            {
                return new OperationResult(false, "No puedes reutilizar una contraseña utilizada anteriormente.");
            }
        }

        var newHash = _crypto.HashArgon2id(newPassword);
        if (cred is not null)
        {
            cred.HashContrasena = newHash;
            cred.AlgoritmoHash = "argon2id";
            cred.CostoHash = 12;
            cred.FechaUltimoCambio = utcNow;
            cred.RequiereCambio = false;
        }

        _db.HistorialCredencial.Add(new HistorialCredencial
        {
            IdUsuario = tokenRow.IdUsuario,
            HashAnterior = newHash,
            AlgoritmoHash = "argon2id",
            FechaRegistro = utcNow
        });

        tokenRow.FechaUso = utcNow;

        // Invalidar sesiones activas tras cambio de contraseña
        var activeSessions = await _db.SesionUsuario
            .Where(s => s.IdUsuario == tokenRow.IdUsuario && s.FechaCierre == null && s.FechaExpiracion > utcNow)
            .ToListAsync(cancellationToken);
        foreach (var s in activeSessions)
        {
            s.FechaCierre = utcNow;
            _db.SesionUsuario.Remove(s);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new OperationResult(true, "Contraseña actualizada correctamente. Ya puedes iniciar sesión.");
    }

    public async Task LogoutAsync(long userId, string? sessionHash, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionHash))
        {
            return;
        }

        var utcNow = _clock.UtcNow;
        var session = await _db.SesionUsuario
            .FirstOrDefaultAsync(s => s.IdUsuario == userId && s.HashToken == sessionHash, cancellationToken);

        if (session is not null)
        {
            session.FechaCierre = utcNow;
            _db.SesionUsuario.Remove(session);
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<bool> IsSessionValidAsync(long userId, string sessionHash, CancellationToken cancellationToken = default)
    {
        var utcNow = _clock.UtcNow;
        return await _db.SesionUsuario.AnyAsync(s =>
            s.IdUsuario == userId &&
            s.HashToken == sessionHash &&
            s.FechaCierre == null &&
            s.FechaExpiracion > utcNow,
            cancellationToken);
    }

    public async Task<int> SeedDemoPasswordsAsync(string demoPassword, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(demoPassword);

        var utcNow = _clock.UtcNow;
        var credentials = await _db.CredencialUsuario.ToListAsync(cancellationToken);
        foreach (var cred in credentials)
        {
            cred.HashContrasena = _crypto.HashArgon2id(demoPassword);
            cred.AlgoritmoHash = "argon2id";
            cred.CostoHash = 12;
            cred.FechaUltimoCambio = utcNow;
            cred.RequiereCambio = false;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return credentials.Count;
    }

    private async Task<ClaimsPrincipal> IssueSessionPrincipalAsync(
        Usuario user,
        string ip,
        string userAgent,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var ua = string.IsNullOrWhiteSpace(userAgent) ? "UnknownAgent" : Truncate(userAgent, 255);
        var deviceFingerprint = _crypto.ComputeSha256Hex($"{user.IdUsuario}:{ua}");

        var device = await _db.DispositivoUsuario
            .FirstOrDefaultAsync(d => d.IdUsuario == user.IdUsuario && d.HuellaDispositivo == deviceFingerprint, cancellationToken);

        if (device is null)
        {
            device = new DispositivoUsuario
            {
                IdUsuario = user.IdUsuario,
                NombreDispositivo = "Navegador Web",
                SistemaOperativo = ParseOsFromUserAgent(ua),
                HuellaDispositivo = deviceFingerprint,
                EsConfiable = false,
                UltimoAcceso = utcNow
            };
            _db.DispositivoUsuario.Add(device);
            await _db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            device.UltimoAcceso = utcNow;
        }

        var rawSessionToken = _crypto.GenerateSecureToken(32);
        var sessionHash = _crypto.ComputeSha256Hex(rawSessionToken);

        var sesion = new SesionUsuario
        {
            IdUsuario = user.IdUsuario,
            IdDispositivoUsuario = device.IdDispositivoUsuario,
            HashToken = sessionHash,
            IpOrigen = ip,
            AgenteUsuario = ua,
            FechaInicio = utcNow,
            FechaExpiracion = utcNow.AddHours(8)
        };
        _db.SesionUsuario.Add(sesion);
        await _db.SaveChangesAsync(cancellationToken);

        user.UltimoAcceso = utcNow;

        _db.BitacoraAcceso.Add(new BitacoraAcceso
        {
            IdUsuario = user.IdUsuario,
            IdSesionUsuario = sesion.IdSesionUsuario,
            CorreoIntentado = user.Correo,
            IpOrigen = ip,
            Resultado = "EXITOSO",
            MotivoFallo = null,
            FechaEvento = utcNow
        });
        await _db.SaveChangesAsync(cancellationToken);

        var roles = await _db.UsuarioRol
            .Where(ur => ur.IdUsuario == user.IdUsuario && (ur.FechaExpiracion == null || ur.FechaExpiracion > utcNow))
            .Select(ur => new { ur.IdRol, ur.IdRolNavigation.CodigoRol })
            .ToListAsync(cancellationToken);

        var roleIds = roles.Select(r => r.IdRol).ToList();
        var permissions = await _db.RolPermiso
            .Where(rp => roleIds.Contains(rp.IdRol))
            .Select(rp => rp.IdPermisoNavigation.CodigoPermiso)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (roles.Any(r => r.CodigoRol == "OFICIAL_PRIVACIDAD"))
        {
            foreach (var privPerm in new[] { "ARCO_RESOLVER", "ARCO_VER_CONSENTIMIENTOS", "AUD_CONSULTAR_BITACORA" })
            {
                if (!permissions.Contains(privPerm))
                {
                    permissions.Add(privPerm);
                }
            }
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.IdUsuario.ToString()),
            new(ClaimTypes.Name, user.NombreUsuario),
            new(ClaimTypes.Email, user.Correo),
            new("bt:session_hash", sessionHash),
            new("bt:hotswap_epoch", _epochProvider.CurrentEpoch)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role.CodigoRol));
        }

        foreach (var perm in permissions)
        {
            claims.Add(new Claim("permiso", perm));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookies"));
    }

    private async Task<bool> HasActiveLockoutAsync(long userId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var sampleSeedCutoff = utcNow.AddHours(-24);
        return await _db.BloqueoCuenta.AnyAsync(b =>
            b.IdUsuario == userId &&
            ((b.FechaDesbloqueo != null && b.FechaDesbloqueo > utcNow) ||
             (b.FechaDesbloqueo == null && (b.TipoBloqueo != "TEMPORAL" || b.FechaInicio >= sampleSeedCutoff))),
            cancellationToken);
    }

    private async Task EvaluateAndApplyLockoutAsync(long userId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var maxAttempts = await _db.UsuarioRol
            .Where(ur => ur.IdUsuario == userId && (ur.FechaExpiracion == null || ur.FechaExpiracion > utcNow))
            .Join(_db.PoliticaContrasena, ur => ur.IdRol, p => p.IdRol, (ur, p) => p.MaxIntentosFallidos)
            .OrderBy(m => m)
            .FirstOrDefaultAsync(cancellationToken);

        if (maxAttempts <= 0)
        {
            maxAttempts = 5;
        }

        var lastSuccess = await _db.BitacoraAcceso
            .Where(b => b.IdUsuario == userId && b.Resultado == "EXITOSO")
            .MaxAsync(b => (DateTime?)b.FechaEvento, cancellationToken);

        var lastLockout = await _db.BloqueoCuenta
            .Where(b => b.IdUsuario == userId)
            .MaxAsync(b => (DateTime?)b.FechaInicio, cancellationToken);

        var since = new[] { lastSuccess, lastLockout }.Where(d => d.HasValue).Max() ?? DateTime.MinValue;

        var recentFailures = await _db.BitacoraAcceso
            .CountAsync(b =>
                b.IdUsuario == userId &&
                b.Resultado == "FALLIDO" &&
                b.FechaEvento > since,
                cancellationToken);

        if (recentFailures >= maxAttempts)
        {
            _db.BloqueoCuenta.Add(new BloqueoCuenta
            {
                IdUsuario = userId,
                TipoBloqueo = "TEMPORAL",
                Motivo = $"Bloqueo automático tras {recentFailures} intentos fallidos consecutivos.",
                FechaInicio = utcNow,
                FechaDesbloqueo = utcNow.AddMinutes(DefaultLockoutMinutes)
            });
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task RecordAccessLogAsync(
        long? userId,
        long? sessionId,
        string correoIntentado,
        string ip,
        string resultado,
        string motivoFallo,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        _db.BitacoraAcceso.Add(new BitacoraAcceso
        {
            IdUsuario = userId,
            IdSesionUsuario = sessionId,
            CorreoIntentado = correoIntentado,
            IpOrigen = ip,
            Resultado = resultado,
            MotivoFallo = motivoFallo,
            FechaEvento = utcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static string NormalizeIp(string? ip) =>
        string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : Truncate(ip.Trim(), 50);

    private static string Truncate(string value, int maxLen) =>
        value.Length <= maxLen ? value : value[..maxLen];

    private static string ParseOsFromUserAgent(string ua)
    {
        if (ua.Contains("Windows", StringComparison.OrdinalIgnoreCase)) return "Windows";
        if (ua.Contains("Mac OS", StringComparison.OrdinalIgnoreCase)) return "macOS";
        if (ua.Contains("Android", StringComparison.OrdinalIgnoreCase)) return "Android";
        if (ua.Contains("Linux", StringComparison.OrdinalIgnoreCase)) return "Linux";
        return "WebBrowser";
    }
}
