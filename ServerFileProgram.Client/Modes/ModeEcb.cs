using ServerFileProgram.Client.Cryptography;

namespace ServerFileProgram.Client.Modes;

internal static class ModeEcb
{
    internal static byte[] Encrypt(
        byte[] input,
        IBlockCipher cipher)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        return Process(input, cipher, true);
    }

    internal static byte[] Decrypt(
        byte[] input,
        IBlockCipher cipher)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        return Process(input, cipher, false);
    }

    private static byte[] Process(
        byte[] input,
        IBlockCipher cipher,
        bool encrypt)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        CipherModesPrimitives.ValidateAlignedInput(input, cipher);

        byte[] output = new byte[input.Length];
        int blockSize = cipher.BlockSizeBytes;

        for (int offset = 0; offset < input.Length; offset += blockSize)
        {
            byte[] block = input.AsSpan(offset, blockSize).ToArray();
            byte[] transformed = CipherModesPrimitives.TransformBlock(
                cipher,
                block,
                encrypt);
            transformed.CopyTo(output, offset);
        }

        return output;
    }
}
