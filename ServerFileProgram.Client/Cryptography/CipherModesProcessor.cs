using System.Security.Cryptography;
using ServerFileProgram.Shared.Types;

using ServerFileProgram.Client.Ciphers;
using ServerFileProgram.Client.Modes;
using ServerFileProgram.Client.Paddings;

namespace ServerFileProgram.Client.Cryptography;

public static class CipherModesProcessor
{
    public static byte[] CreateInitializationVector(ModeType mode)
    {
        ValidateMode(mode);

        if (mode == ModeType.Ecb)
        {
            throw new ArgumentException(
                "Режиму ECB вектор инициализации не требуется.",
                nameof(mode));
        }

        int ivSize = CipherModesPrimitives.BlockSizeBytes;
        if (mode == ModeType.RandomDelta)
        {
            ivSize = CipherModesPrimitives.RandomDeltaIvSize;
        }

        byte[] iv = RandomNumberGenerator.GetBytes(ivSize);

        if (mode == ModeType.RandomDelta)
        {
            // Delta is an odd 64-bit big-endian value, as in OK1.
            iv[^1] |= 1;
        }

        return iv;
    }

    public static byte[] Encrypt(
        byte[] input,
        IBlockCipher cipher,
        ModeType mode,
        byte[]? iv)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        ValidateMode(mode);
        CipherModesPrimitives.ValidateInitializationVector(mode, iv);
        CipherModesPrimitives.ValidateAlignedInput(input, cipher);

        if (mode == ModeType.Ecb)
        {
            return ModeEcb.Encrypt(input, cipher);
        }

        byte[] initializationVector = iv
            ?? throw new ArgumentNullException(nameof(iv));

        switch (mode)
        {
            case ModeType.Cbc:
                return ModeCbc.Encrypt(
                    input,
                    cipher,
                    initializationVector);
            case ModeType.Pcbc:
                return ModePcbc.Encrypt(
                    input,
                    cipher,
                    initializationVector);
            case ModeType.Cfb:
                return ModeCfb.Encrypt(
                    input,
                    cipher,
                    initializationVector);
            case ModeType.Ofb:
                return ModeOfb.Encrypt(
                    input,
                    cipher,
                    initializationVector);
            case ModeType.Ctr:
                return ModeCtr.Encrypt(
                    input,
                    cipher,
                    initializationVector);
            case ModeType.RandomDelta:
                return ModeRandomDelta.Encrypt(
                    input,
                    cipher,
                    initializationVector);
            default:
                throw new ArgumentOutOfRangeException(nameof(mode));
        }
    }

    public static byte[] Decrypt(
        byte[] input,
        IBlockCipher cipher,
        ModeType mode,
        byte[]? iv)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        ValidateMode(mode);
        CipherModesPrimitives.ValidateInitializationVector(mode, iv);
        CipherModesPrimitives.ValidateAlignedInput(input, cipher);

        if (mode == ModeType.Ecb)
        {
            return ModeEcb.Decrypt(input, cipher);
        }

        byte[] initializationVector = iv
            ?? throw new ArgumentNullException(nameof(iv));

        switch (mode)
        {
            case ModeType.Cbc:
                return ModeCbc.Decrypt(
                    input,
                    cipher,
                    initializationVector);
            case ModeType.Pcbc:
                return ModePcbc.Decrypt(
                    input,
                    cipher,
                    initializationVector);
            case ModeType.Cfb:
                return ModeCfb.Decrypt(
                    input,
                    cipher,
                    initializationVector);
            case ModeType.Ofb:
                return ModeOfb.Decrypt(
                    input,
                    cipher,
                    initializationVector);
            case ModeType.Ctr:
                return ModeCtr.Decrypt(
                    input,
                    cipher,
                    initializationVector);
            case ModeType.RandomDelta:
                return ModeRandomDelta.Decrypt(
                    input,
                    cipher,
                    initializationVector);
            default:
                throw new ArgumentOutOfRangeException(nameof(mode));
        }
    }

    private static void ValidateMode(ModeType mode)
    {
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }
    }
}
