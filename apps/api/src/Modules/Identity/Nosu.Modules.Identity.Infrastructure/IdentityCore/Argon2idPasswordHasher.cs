using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain.Users;

namespace Nosu.Modules.Identity.Infrastructure.IdentityCore;

public sealed class PasswordHashingOptions
{
    public const string SectionName = "Identity:PasswordHashing";

    public int MemorySizeKiB { get; set; } = 19_456;

    public int Iterations { get; set; } = 2;

    public int DegreeOfParallelism { get; set; } = 1;

    public int SaltSizeBytes { get; set; } = 16;

    public int HashSizeBytes { get; set; } = 32;

    public int MaxConcurrency { get; set; } = 4;
}

internal sealed class Argon2idPasswordHasher
    : IPasswordHasher, IPasswordHasher<User>, IDisposable
{
    private readonly PasswordHashingOptions _options;
    private readonly SemaphoreSlim _concurrencyGate;
    private readonly string _dummyHash;

    public Argon2idPasswordHasher(IOptions<PasswordHashingOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
        ValidateOptions(_options);

        _concurrencyGate = new SemaphoreSlim(_options.MaxConcurrency, _options.MaxConcurrency);
        _dummyHash = ComputePhcHash("Nosu#DummyTimingAnchor2026!", _options.MemorySizeKiB, _options.Iterations, _options.DegreeOfParallelism);
    }

    public string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);
        return ComputePhcHash(password, _options.MemorySizeKiB, _options.Iterations, _options.DegreeOfParallelism);
    }

    public PasswordVerificationOutcome Verify(string password, string passwordHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(passwordHash))
        {
            return PasswordVerificationOutcome.Failed;
        }

        if (!TryParsePhc(passwordHash, out var memoryKiB, out var iterations, out var parallelism, out var salt, out var expectedHash))
        {
            return PasswordVerificationOutcome.Failed;
        }

        var computed = ComputeRawHash(password, salt, memoryKiB, iterations, parallelism, expectedHash.Length);
        try
        {
            if (!CryptographicOperations.FixedTimeEquals(computed, expectedHash))
            {
                return PasswordVerificationOutcome.Failed;
            }

            var needsRehash =
                memoryKiB < _options.MemorySizeKiB ||
                iterations < _options.Iterations ||
                parallelism < _options.DegreeOfParallelism ||
                expectedHash.Length < _options.HashSizeBytes;

            return needsRehash
                ? PasswordVerificationOutcome.SuccessRehashNeeded
                : PasswordVerificationOutcome.Success;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(computed);
        }
    }

    public void VerifyDummy(string password)
    {
        _ = Verify(password, _dummyHash);
    }

    public string HashPassword(User user, string password) => Hash(password);

    public PasswordVerificationResult VerifyHashedPassword(
        User user,
        string hashedPassword,
        string providedPassword) =>
        Verify(providedPassword, hashedPassword) switch
        {
            PasswordVerificationOutcome.Success => PasswordVerificationResult.Success,
            PasswordVerificationOutcome.SuccessRehashNeeded => PasswordVerificationResult.SuccessRehashNeeded,
            _ => PasswordVerificationResult.Failed,
        };

    public void Dispose() => _concurrencyGate.Dispose();

    private string ComputePhcHash(string password, int memoryKiB, int iterations, int parallelism)
    {
        var salt = RandomNumberGenerator.GetBytes(_options.SaltSizeBytes);
        var hash = ComputeRawHash(password, salt, memoryKiB, iterations, parallelism, _options.HashSizeBytes);
        try
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"$argon2id$v=19$m={memoryKiB},t={iterations},p={parallelism}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(hash);
        }
    }

    private byte[] ComputeRawHash(
        string password,
        byte[] salt,
        int memoryKiB,
        int iterations,
        int parallelism,
        int hashSizeBytes)
    {
        var passwordBytes = Encoding.UTF8.GetBytes(password);
        _concurrencyGate.Wait();
        try
        {
            using var argon2 = new Argon2id(passwordBytes)
            {
                Salt = salt,
                MemorySize = memoryKiB,
                Iterations = iterations,
                DegreeOfParallelism = parallelism,
            };

            return argon2.GetBytes(hashSizeBytes);
        }
        finally
        {
            _concurrencyGate.Release();
            CryptographicOperations.ZeroMemory(passwordBytes);
        }
    }

    private static bool TryParsePhc(
        string phc,
        out int memoryKiB,
        out int iterations,
        out int parallelism,
        out byte[] salt,
        out byte[] hash)
    {
        memoryKiB = 0;
        iterations = 0;
        parallelism = 0;
        salt = [];
        hash = [];

        var parts = phc.Split('$');
        if (parts.Length != 6 ||
            parts[0].Length != 0 ||
            !string.Equals(parts[1], "argon2id", StringComparison.Ordinal) ||
            !string.Equals(parts[2], "v=19", StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var param in parts[3].Split(','))
        {
            if (param.StartsWith("m=", StringComparison.Ordinal) &&
                int.TryParse(param.AsSpan(2), CultureInfo.InvariantCulture, out var m))
            {
                memoryKiB = m;
            }
            else if (param.StartsWith("t=", StringComparison.Ordinal) &&
                int.TryParse(param.AsSpan(2), CultureInfo.InvariantCulture, out var t))
            {
                iterations = t;
            }
            else if (param.StartsWith("p=", StringComparison.Ordinal) &&
                int.TryParse(param.AsSpan(2), CultureInfo.InvariantCulture, out var p))
            {
                parallelism = p;
            }
            else
            {
                return false;
            }
        }

        if (memoryKiB <= 0 || iterations <= 0 || parallelism <= 0)
        {
            return false;
        }

        try
        {
            salt = Convert.FromBase64String(parts[4]);
            hash = Convert.FromBase64String(parts[5]);
        }
        catch (FormatException)
        {
            return false;
        }

        return salt.Length >= 8 && hash.Length >= 16;
    }

    private static void ValidateOptions(PasswordHashingOptions options)
    {
        if (options.MemorySizeKiB < 8 ||
            options.Iterations < 1 ||
            options.DegreeOfParallelism < 1 ||
            options.SaltSizeBytes < 16 ||
            options.HashSizeBytes < 16 ||
            options.MaxConcurrency < 1)
        {
            throw new InvalidOperationException("Invalid Argon2id password hashing configuration.");
        }
    }
}
