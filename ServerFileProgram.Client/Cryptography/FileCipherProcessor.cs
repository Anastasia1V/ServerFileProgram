using ServerFileProgram.Shared.Types;

using ServerFileProgram.Client.Ciphers;
using ServerFileProgram.Client.Modes;
using ServerFileProgram.Client.Paddings;

namespace ServerFileProgram.Client.Cryptography;

public static class FileCipherProcessor
{
    private const int BlockSizeBytes = 16;
    private const int MinimumRc6Rounds = 1;
    private const int MaximumRc6Rounds = 255;

    public static EncryptionResult Encrypt(
        byte[] plaintext,
        byte[] key,
        FileCipherParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(parameters);
        ValidateParameters(parameters, key.Length);

        using IBlockCipher cipher = CipherResolver.Create(
            parameters.Algorithm,
            parameters.Rounds);
        if (cipher.BlockSizeBytes != BlockSizeBytes)
        {
            throw new InvalidOperationException(
                "Размер блока алгоритма должен составлять 16 байт.");
        }

        cipher.SetKey(key);

        byte[] padded = PaddingsProcessor.AddPadding(
            plaintext,
            parameters.PaddingMode);
        byte[]? iv = null;

        if (parameters.CipherMode != ModeType.Ecb)
        {
            iv = CipherModesProcessor.CreateInitializationVector(
                parameters.CipherMode);
        }

        byte[] ciphertext = CipherModesProcessor.Encrypt(
            padded,
            cipher,
            parameters.CipherMode,
            iv);

        return new EncryptionResult(ciphertext, iv);
    }

    public static byte[] Decrypt(
        byte[] ciphertext,
        byte[] key,
        FileCipherParameters parameters,
        byte[]? iv,
        long originalSizeBytes)
    {
        ArgumentNullException.ThrowIfNull(ciphertext);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(parameters);
        ValidateParameters(parameters, key.Length);

        if (originalSizeBytes < 0 || originalSizeBytes > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(originalSizeBytes));
        }

        using IBlockCipher cipher = CipherResolver.Create(
            parameters.Algorithm,
            parameters.Rounds);
        if (cipher.BlockSizeBytes != BlockSizeBytes)
        {
            throw new InvalidOperationException(
                "Размер блока алгоритма должен составлять 16 байт.");
        }

        cipher.SetKey(key);

        byte[] padded = CipherModesProcessor.Decrypt(
            ciphertext,
            cipher,
            parameters.CipherMode,
            iv);

        return PaddingsProcessor.RemovePadding(
            padded,
            parameters.PaddingMode,
            originalSizeBytes);
    }

    public static int GetMagentaRoundCount(int keySizeBytes)
    {
        if (keySizeBytes == 16 || keySizeBytes == 24)
        {
            return 6;
        }

        if (keySizeBytes == 32)
        {
            return 8;
        }

        throw new ArgumentOutOfRangeException(nameof(keySizeBytes));
    }

    private static void ValidateParameters(
        FileCipherParameters parameters,
        int actualKeySizeBytes)
    {
        if (!IsSupportedKeySize(parameters.KeySizeBytes))
        {
            throw new ArgumentOutOfRangeException(
                nameof(parameters),
                "Длина ключа должна составлять 16, 24 или 32 байта.");
        }

        if (actualKeySizeBytes != parameters.KeySizeBytes)
        {
            throw new ArgumentException(
                "Длина ключа не совпадает с параметрами шифрования.",
                nameof(actualKeySizeBytes));
        }

        if (!Enum.IsDefined(parameters.Algorithm)
            || !Enum.IsDefined(parameters.CipherMode)
            || !Enum.IsDefined(parameters.PaddingMode))
        {
            throw new ArgumentOutOfRangeException(nameof(parameters));
        }

        if (parameters.Algorithm == AlgorithmType.Magenta)
        {
            int expectedRounds = GetMagentaRoundCount(
                parameters.KeySizeBytes);

            if (parameters.Rounds != expectedRounds)
            {
                throw new ArgumentException(
                    "Количество раундов MAGENTA определяется длиной ключа.",
                    nameof(parameters));
            }
        }
        else if (parameters.Rounds < MinimumRc6Rounds
            || parameters.Rounds > MaximumRc6Rounds)
        {
            throw new ArgumentOutOfRangeException(
                nameof(parameters),
                "Количество раундов RC6 должно быть от 1 до 255.");
        }

    }

    private static bool IsSupportedKeySize(int keySizeBytes)
    {
        return keySizeBytes == 16
            || keySizeBytes == 24
            || keySizeBytes == 32;
    }
}
