using ServerFileProgram.Client.Cryptography;

namespace ServerFileProgram.Client.Modes;

internal static class ModeOfb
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
        CipherModesPrimitives.ValidateAlignedInput(input, cipher);

        if (iv.Length != CipherModesPrimitives.BlockSizeBytes)
        {
            throw new ArgumentException(
                "Для OFB IV должен иметь длину 16 байт.",
                nameof(iv));
        }

        byte[] output = new byte[input.Length];
        byte[] previous = (byte[])iv.Clone();
        int blockSize = cipher.BlockSizeBytes;

        for (int offset = 0; offset < input.Length; offset += blockSize)
        {
            previous = CipherModesPrimitives.TransformBlock(
                cipher,
                previous,
                true);
            byte[] block = input.AsSpan(offset, blockSize).ToArray();
            byte[] transformed = CipherModesPrimitives.Xor(block, previous);
            transformed.CopyTo(output, offset);
        }

        return output;
    }
}
