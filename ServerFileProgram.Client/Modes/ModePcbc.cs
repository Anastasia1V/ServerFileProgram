using ServerFileProgram.Client.Cryptography;

namespace ServerFileProgram.Client.Modes;

internal static class ModePcbc
{
    internal static byte[] Encrypt(
        byte[] input,
        IBlockCipher cipher,
        byte[] iv)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        ArgumentNullException.ThrowIfNull(iv);
        return Process(input, cipher, iv, true);
    }

    internal static byte[] Decrypt(
        byte[] input,
        IBlockCipher cipher,
        byte[] iv)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        ArgumentNullException.ThrowIfNull(iv);
        return Process(input, cipher, iv, false);
    }

    private static byte[] Process(
        byte[] input,
        IBlockCipher cipher,
        byte[] iv,
        bool encrypt)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        ArgumentNullException.ThrowIfNull(iv);
        CipherModesPrimitives.ValidateAlignedInput(input, cipher);

        if (iv.Length != CipherModesPrimitives.BlockSizeBytes)
        {
            throw new ArgumentException(
                "Для PCBC IV должен иметь длину 16 байт.",
                nameof(iv));
        }

        byte[] output = new byte[input.Length];
        byte[] previous = (byte[])iv.Clone();
        int blockSize = cipher.BlockSizeBytes;

        for (int offset = 0; offset < input.Length; offset += blockSize)
        {
            byte[] block = input.AsSpan(offset, blockSize).ToArray();
            byte[] mixed = CipherModesPrimitives.Xor(block, previous);
            byte[] transformed;

            if (encrypt)
            {
                transformed = CipherModesPrimitives.TransformBlock(
                    cipher,
                    mixed,
                    true);
                previous = CipherModesPrimitives.Xor(block, transformed);
            }
            else
            {
                byte[] decrypted = CipherModesPrimitives.TransformBlock(
                    cipher,
                    block,
                    false);
                transformed = CipherModesPrimitives.Xor(decrypted, previous);
                previous = CipherModesPrimitives.Xor(block, transformed);
            }

            transformed.CopyTo(output, offset);
        }

        return output;
    }
}
