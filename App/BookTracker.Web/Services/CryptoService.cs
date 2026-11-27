using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Isopoh.Cryptography.Argon2;
using Isopoh.Cryptography.SecureArray;

namespace BookTracker.Web.Services;

public interface ICryptoService
{
    string DummyArgon2Hash { get; }
    string HashArgon2id(string password);
    bool VerifyPassword(string storedHash, string candidatePassword, out bool needsRehash);
    string ComputeSha256Hex(string rawInput);
    string GenerateSecureToken(int numBytes = 32);
    string EncryptTotpSecret(string plainBase32Secret);
    bool TryDecryptTotpSecret(string cipherPayload, out string plainBase32Secret);
}

/// <summary>
/// Servicio criptográfico centralizado:
/// - Argon2id PHC (m=65536 KiB, t=3, p=4, sal 16 bytes)
/// - Verificación bcrypt ($2b$ costo >= 12) con rehash transparente hacia Argon2id
/// - Cifrado autenticado AES-256-GCM para secretos TOTP
/// - Resúmenes SHA-256 y generación CSPRNG de tokens de 256 bits
/// </summary>
public sealed class CryptoService : ICryptoService
{
    public const int Argon2MemoryCostKiB = 65536;
    public const int Argon2TimeCost = 3;
    public const int Argon2Parallelism = 4;
    public const int Argon2SaltLengthBytes = 16;
    public const int Argon2HashLengthBytes = 32;
    public const int MinBcryptCost = 12;

    private const string TotpCipherPrefix = "aes256gcm:v1:";
    private static readonly Regex Argon2ParamsRegex = new(
        @"^\$argon2id\$v=(\d+)\$m=(\d+),t=(\d+),p=(\d+)\$",
        RegexOptions.Compiled);

    private readonly byte[] _aesKey;
    private readonly Lazy<string> _dummyHash;

    public CryptoService(IConfiguration configuration)
    {
        _aesKey = ResolveAes256Key(configuration);
        _dummyHash = new Lazy<string>(() => HashArgon2id("BookTracker#DummyTimingEqualizer!2026"));
    }

    public string DummyArgon2Hash => _dummyHash.Value;

    public string HashArgon2id(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        var salt = RandomNumberGenerator.GetBytes(Argon2SaltLengthBytes);
        var passwordBytes = Encoding.UTF8.GetBytes(password);

        var config = new Argon2Config
        {
            Type = Argon2Type.HybridAddressing,
            Version = Argon2Version.Nineteen,
            MemoryCost = Argon2MemoryCostKiB,
            TimeCost = Argon2TimeCost,
            Lanes = Argon2Parallelism,
            Threads = Argon2Parallelism,
            Salt = salt,
            HashLength = Argon2HashLengthBytes,
            Password = passwordBytes
        };

        using var argon2 = new Argon2(config);
        using SecureArray<byte> hash = argon2.Hash();
        return config.EncodeString(hash.Buffer);
    }

    public bool VerifyPassword(string storedHash, string candidatePassword, out bool needsRehash)
    {
        needsRehash = false;
        if (string.IsNullOrWhiteSpace(storedHash) || string.IsNullOrEmpty(candidatePassword))
        {
            return false;
        }

        if (storedHash.StartsWith("$argon2id$", StringComparison.Ordinal))
        {
            var valid = Argon2.Verify(storedHash, candidatePassword);
            if (valid)
            {
                needsRehash = NeedsArgon2Rehash(storedHash);
            }
            return valid;
        }

        if (storedHash.StartsWith("$2a$", StringComparison.Ordinal) ||
            storedHash.StartsWith("$2b$", StringComparison.Ordinal) ||
            storedHash.StartsWith("$2y$", StringComparison.Ordinal))
        {
            var valid = BCrypt.Net.BCrypt.Verify(candidatePassword, storedHash);
            if (valid)
            {
                // Migrar bcrypt hacia Argon2id en el siguiente inicio de sesión exitoso
                needsRehash = true;
            }
            return valid;
        }

        return false;
    }

    public string ComputeSha256Hex(string rawInput)
    {
        ArgumentNullException.ThrowIfNull(rawInput);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawInput));
        return Convert.ToHexStringLower(bytes);
    }

    public string GenerateSecureToken(int numBytes = 32)
    {
        var bytes = RandomNumberGenerator.GetBytes(numBytes);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public string EncryptTotpSecret(string plainBase32Secret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plainBase32Secret);

        var nonce = RandomNumberGenerator.GetBytes(12);
        var plainBytes = Encoding.UTF8.GetBytes(plainBase32Secret);
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[16];

        using var aes = new AesGcm(_aesKey, 16);
        aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

        return $"{TotpCipherPrefix}{Convert.ToBase64String(nonce)}:{Convert.ToBase64String(cipherBytes)}:{Convert.ToBase64String(tag)}";
    }

    public bool TryDecryptTotpSecret(string cipherPayload, out string plainBase32Secret)
    {
        plainBase32Secret = string.Empty;
        if (string.IsNullOrWhiteSpace(cipherPayload) || !cipherPayload.StartsWith(TotpCipherPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var parts = cipherPayload[TotpCipherPrefix.Length..].Split(':');
        if (parts.Length != 3)
        {
            return false;
        }

        try
        {
            var nonce = Convert.FromBase64String(parts[0]);
            var cipherBytes = Convert.FromBase64String(parts[1]);
            var tag = Convert.FromBase64String(parts[2]);
            var plainBytes = new byte[cipherBytes.Length];

            using var aes = new AesGcm(_aesKey, 16);
            aes.Decrypt(nonce, cipherBytes, tag, plainBytes);
            plainBase32Secret = Encoding.UTF8.GetString(plainBytes);
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static bool NeedsArgon2Rehash(string phc)
    {
        var match = Argon2ParamsRegex.Match(phc);
        if (!match.Success)
        {
            return true;
        }

        var version = int.Parse(match.Groups[1].Value);
        var memory = int.Parse(match.Groups[2].Value);
        var time = int.Parse(match.Groups[3].Value);
        var parallelism = int.Parse(match.Groups[4].Value);

        return version < 19 ||
               memory < Argon2MemoryCostKiB ||
               time < Argon2TimeCost ||
               parallelism < Argon2Parallelism;
    }

    private static byte[] ResolveAes256Key(IConfiguration configuration)
    {
        var raw = configuration["BT_TOTP_KEY"]
            ?? configuration["Security:TotpKey"]
            ?? Environment.GetEnvironmentVariable("BT_TOTP_KEY");

        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new InvalidOperationException(
                "Falta la llave AES-256-GCM para 2FA (variable de entorno BT_TOTP_KEY o user-secret Security:TotpKey).");
        }

        try
        {
            var decoded = Convert.FromBase64String(raw.Trim());
            if (decoded.Length == 32)
            {
                return decoded;
            }
        }
        catch (FormatException)
        {
            // Se deriva a 32 bytes mediante SHA-256 abajo si no es Base64 de 32 bytes
        }

        return SHA256.HashData(Encoding.UTF8.GetBytes(raw.Trim()));
    }
}
