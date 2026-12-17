using ServerFileProgram.Client.Cryptography;

namespace ServerFileProgram.Client.Modes;

internal static class ModeRandomDelta
{
    internal static byte[] Encrypt(
        byte[] input,
        IBlockCipher cipher,
        byte[] iv)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        ArgumentNullException.ThrowIfNull(iv);
        return Process(input, cipher, iv);
    }

    internal static byte[] Decrypt(
        byte[] input,
        IBlockCipher cipher,
        byte[] iv)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        ArgumentNullException.ThrowIfNull(iv);
        return Process(input, cipher, iv);
    }

    private static byte[] Process(
        byte[] input,
        IBlockCipher cipher,
        byte[] iv)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        ArgumentNullException.ThrowIfNull(iv);

        if (iv.Length != CipherModesPrimitives.RandomDeltaIvSize)
        {
            throw new ArgumentException(
                "Для Random Delta IV должен иметь длину 24 байта.",
                nameof(iv));
        }

        if ((iv[^1] & 1) == 0)
        {
            throw new ArgumentException(
                "Дельта Random Delta должна быть нечётной.",
                nameof(iv));
        }

        byte[] delta = iv.AsSpan(
            CipherModesPrimitives.BlockSizeBytes,
            CipherModesPrimitives.RandomDeltaBytes).ToArray();
        return CounterModesProcessor.Process(input, cipher, iv, delta);
    }
}
