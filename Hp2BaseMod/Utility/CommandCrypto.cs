// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Steamworks;

namespace Hp2BaseMod.Utility;

/// <summary>
/// Cryptographic and Steam ID helpers for encrypted commands and hidden easter eggs.
/// </summary>
public static class CommandCrypto
{
    private const byte FORMAT_VERSION = 1;
    private const int SALT_SIZE = 16;
    private const int KEY_SIZE = 32;
    private const int TAG_SIZE = 16;
    private const int PBKDF2_ITERATIONS = 10000;
    private const string BASE32_ALPHABET = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    internal static Func<ulong?> SteamIdOverrideForTesting
    {
        get => _steamIdOverrideForTesting;
        set => _steamIdOverrideForTesting = value;
    }

    private static Func<ulong?> _steamIdOverrideForTesting;

    /// <summary>
    /// Encrypts a command string using AES-256-CBC + HMAC-SHA256 (Encrypt-then-MAC)
    /// derived from <paramref name="key"/> and a random 16-byte salt/IV, encoded as
    /// case-insensitive Base32 (<c>A-Z2-7</c>) so it survives the Cellphone Code App's
    /// automatic uppercasing.
    /// </summary>
    /// <param name="commandText">The plaintext command string to encrypt.</param>
    /// <param name="key">The secret key or Steam ID string.</param>
    /// <returns>An authenticated, Base32-encoded encrypted command string.</returns>
    public static string Encrypt(string commandText, string key)
    {
        if (commandText == null) throw new ArgumentNullException(nameof(commandText));
        if (string.IsNullOrEmpty(key)) throw new ArgumentException("Encryption key cannot be null or empty.", nameof(key));

        var saltAndIv = new byte[SALT_SIZE];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(saltAndIv);
        }

        DeriveKeys(key, saltAndIv, out var encKey, out var macKey);

        byte[] ciphertext;
        using (var aes = Aes.Create())
        {
            aes.KeySize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = encKey;
            aes.IV = saltAndIv;

            using (var ms = new MemoryStream())
            {
                using (var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                {
                    var plainBytes = Encoding.UTF8.GetBytes(commandText);
                    cs.Write(plainBytes, 0, plainBytes.Length);
                    cs.FlushFinalBlock();
                }

                ciphertext = ms.ToArray();
            }
        }

        var headerAndCipher = new byte[1 + SALT_SIZE + ciphertext.Length];
        headerAndCipher[0] = FORMAT_VERSION;
        Buffer.BlockCopy(saltAndIv, 0, headerAndCipher, 1, SALT_SIZE);
        Buffer.BlockCopy(ciphertext, 0, headerAndCipher, 1 + SALT_SIZE, ciphertext.Length);

        var tag = ComputeTruncatedHmac(macKey, headerAndCipher);

        var payload = new byte[headerAndCipher.Length + TAG_SIZE];
        Buffer.BlockCopy(headerAndCipher, 0, payload, 0, headerAndCipher.Length);
        Buffer.BlockCopy(tag, 0, payload, headerAndCipher.Length, TAG_SIZE);

        return EncodeBase32(payload);
    }

    /// <summary>
    /// Attempts to authenticate and decrypt an encrypted command string created by <see cref="Encrypt"/>.
    /// Returns <see langword="false"/> without executing anything if the key is wrong or the payload is malformed.
    /// </summary>
    /// <param name="encryptedCommand">The Base32-encoded encrypted command string.</param>
    /// <param name="key">The secret key or Steam ID string.</param>
    /// <param name="commandText">The decrypted command string when successful.</param>
    /// <returns><see langword="true"/> if authentication and decryption succeeded; otherwise <see langword="false"/>.</returns>
    public static bool TryDecrypt(string encryptedCommand, string key, out string commandText)
    {
        commandText = null;
        if (string.IsNullOrWhiteSpace(encryptedCommand) || string.IsNullOrEmpty(key))
        {
            return false;
        }

        if (!TryDecodeBase32(encryptedCommand, out var payload))
        {
            return false;
        }

        // Minimum: 1B version + 16B IV + 16B (1 AES block) + 16B tag
        if (payload.Length < 1 + SALT_SIZE + 16 + TAG_SIZE)
        {
            return false;
        }

        if (payload[0] != FORMAT_VERSION)
        {
            return false;
        }

        var saltAndIv = new byte[SALT_SIZE];
        Buffer.BlockCopy(payload, 1, saltAndIv, 0, SALT_SIZE);

        var headerAndCipherLen = payload.Length - TAG_SIZE;
        var headerAndCipher = new byte[headerAndCipherLen];
        Buffer.BlockCopy(payload, 0, headerAndCipher, 0, headerAndCipherLen);

        var providedTag = new byte[TAG_SIZE];
        Buffer.BlockCopy(payload, headerAndCipherLen, providedTag, 0, TAG_SIZE);

        DeriveKeys(key, saltAndIv, out var encKey, out var macKey);
        var expectedTag = ComputeTruncatedHmac(macKey, headerAndCipher);

        if (!ConstantTimeEquals(providedTag, expectedTag))
        {
            return false;
        }

        var cipherLen = headerAndCipherLen - (1 + SALT_SIZE);
        if (cipherLen <= 0 || cipherLen % 16 != 0)
        {
            return false;
        }

        var ciphertext = new byte[cipherLen];
        Buffer.BlockCopy(payload, 1 + SALT_SIZE, ciphertext, 0, cipherLen);

        try
        {
            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = encKey;
                aes.IV = saltAndIv;

                using (var ms = new MemoryStream())
                {
                    using (var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Write))
                    {
                        cs.Write(ciphertext, 0, ciphertext.Length);
                        cs.FlushFinalBlock();
                    }

                    commandText = Encoding.UTF8.GetString(ms.ToArray());
                    return true;
                }
            }
        }
        catch (CryptographicException)
        {
            commandText = null;
            return false;
        }
    }

    /// <summary>
    /// Computes an uppercase SHA-256 hex digest of <paramref name="input"/> with an optional <paramref name="salt"/>.
    /// Useful for checking Steam IDs or secret codes without storing raw values in public source code.
    /// </summary>
    /// <param name="input">The input string to hash.</param>
    /// <param name="salt">An optional salt appended with a colon separator.</param>
    /// <returns>The 64-character uppercase hexadecimal SHA-256 digest.</returns>
    public static string HashSha256(string input, string salt = "")
    {
        if (input == null) throw new ArgumentNullException(nameof(input));

        var combined = string.IsNullOrEmpty(salt) ? input : $"{salt}:{input}";
        using (var sha = SHA256.Create())
        {
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(combined));
            var sb = new StringBuilder(hash.Length * 2);
            for (var i = 0; i < hash.Length; i++)
            {
                sb.Append(hash[i].ToString("X2"));
            }

            return sb.ToString();
        }
    }

    /// <summary>
    /// Checks whether <paramref name="input"/> (with optional <paramref name="salt"/>) matches
    /// <paramref name="expectedHexHash"/> using constant-time comparison.
    /// </summary>
    public static bool MatchesSha256(string input, string expectedHexHash, string salt = "")
    {
        if (input == null || string.IsNullOrWhiteSpace(expectedHexHash))
        {
            return false;
        }

        var actual = HashSha256(input, salt);
        var normalizedExpected = expectedHexHash.Trim().ToUpperInvariant();
        if (actual.Length != normalizedExpected.Length)
        {
            return false;
        }

        return ConstantTimeEquals(
            Encoding.ASCII.GetBytes(actual),
            Encoding.ASCII.GetBytes(normalizedExpected));
    }

    /// <summary>
    /// Attempts to read the active player's 64-bit Steam ID when Steam is initialized.
    /// </summary>
    /// <param name="steamId">The player's Steam64 ID if available; otherwise <c>0</c>.</param>
    /// <returns><see langword="true"/> if a valid Steam ID was retrieved; otherwise <see langword="false"/>.</returns>
    public static bool TryGetSteamId(out ulong steamId)
    {
        if (_steamIdOverrideForTesting != null)
        {
            var overrideVal = _steamIdOverrideForTesting();
            if (overrideVal.HasValue && overrideVal.Value != 0)
            {
                steamId = overrideVal.Value;
                return true;
            }

            steamId = 0;
            return false;
        }

        try
        {
            return TryGetSteamIdFromSteamworks(out steamId);
        }
        catch (Exception)
        {
            steamId = 0;
            return false;
        }
    }

    private static bool TryGetSteamIdFromSteamworks(out ulong steamId)
    {
        if (Game.Manager != null
            && Game.Manager.Platform != null
            && Game.Manager.Platform.platformType == PlatformType.STEAM
            && SteamManager.Initialized)
        {
            var id = SteamUser.GetSteamID().m_SteamID;
            if (id != 0)
            {
                steamId = id;
                return true;
            }
        }

        steamId = 0;
        return false;
    }

    /// <summary>
    /// Builds a key string from a Steam ID and optional salt.
    /// </summary>
    public static string BuildSteamKey(ulong steamId, string salt = "")
    {
        return string.IsNullOrEmpty(salt)
            ? steamId.ToString()
            : $"{steamId}:{salt}";
    }

    private static void DeriveKeys(string key, byte[] salt, out byte[] encKey, out byte[] macKey)
    {
        var keyBytes = Encoding.UTF8.GetBytes(key);
        using (var kdf = new Rfc2898DeriveBytes(keyBytes, salt, PBKDF2_ITERATIONS))
        {
            var material = kdf.GetBytes(KEY_SIZE * 2);
            encKey = new byte[KEY_SIZE];
            macKey = new byte[KEY_SIZE];
            Buffer.BlockCopy(material, 0, encKey, 0, KEY_SIZE);
            Buffer.BlockCopy(material, KEY_SIZE, macKey, 0, KEY_SIZE);
        }
    }

    private static byte[] ComputeTruncatedHmac(byte[] macKey, byte[] data)
    {
        using (var hmac = new HMACSHA256(macKey))
        {
            var full = hmac.ComputeHash(data);
            var tag = new byte[TAG_SIZE];
            Buffer.BlockCopy(full, 0, tag, 0, TAG_SIZE);
            return tag;
        }
    }

    private static bool ConstantTimeEquals(byte[] a, byte[] b)
    {
        if (a.Length != b.Length)
        {
            return false;
        }

        var diff = 0;
        for (var i = 0; i < a.Length; i++)
        {
            diff |= a[i] ^ b[i];
        }

        return diff == 0;
    }

    private static string EncodeBase32(byte[] data)
    {
        var sb = new StringBuilder((data.Length * 8 + 4) / 5);
        var buffer = 0;
        var bitsLeft = 0;

        for (var i = 0; i < data.Length; i++)
        {
            buffer = (buffer << 8) | data[i];
            bitsLeft += 8;

            while (bitsLeft >= 5)
            {
                var index = (buffer >> (bitsLeft - 5)) & 0x1F;
                sb.Append(BASE32_ALPHABET[index]);
                bitsLeft -= 5;
            }
        }

        if (bitsLeft > 0)
        {
            var index = (buffer << (5 - bitsLeft)) & 0x1F;
            sb.Append(BASE32_ALPHABET[index]);
        }

        return sb.ToString();
    }

    private static bool TryDecodeBase32(string encoded, out byte[] data)
    {
        var cleaned = encoded.Trim().ToUpperInvariant();
        using (var ms = new MemoryStream())
        {
            var buffer = 0;
            var bitsLeft = 0;

            for (var i = 0; i < cleaned.Length; i++)
            {
                var ch = cleaned[i];
                if (ch == '=' || ch == '-' || char.IsWhiteSpace(ch))
                {
                    continue;
                }

                var val = BASE32_ALPHABET.IndexOf(ch);
                if (val < 0)
                {
                    data = null;
                    return false;
                }

                buffer = (buffer << 5) | val;
                bitsLeft += 5;

                if (bitsLeft >= 8)
                {
                    ms.WriteByte((byte)((buffer >> (bitsLeft - 8)) & 0xFF));
                    bitsLeft -= 8;
                }
            }

            data = ms.ToArray();
            return true;
        }
    }
}
