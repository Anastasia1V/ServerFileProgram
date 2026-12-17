using ServerFileProgram.Client.Ciphers;
using ServerFileProgram.Client.Modes;
using ServerFileProgram.Client.Paddings;

namespace ServerFileProgram.Client.Cryptography;

internal static class CounterModesProcessor
{
    internal static byte[] Process(
        byte[] input,
        IBlockCipher cipher,
        byte[] iv,
        byte[]? delta)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        ArgumentNullException.ThrowIfNull(iv);

        CipherModesPrimitives.ValidateAlignedInput(input, cipher);

        if (iv.Length < CipherModesPrimitives.BlockSizeBytes)
        {
            throw new ArgumentException(
                "Счётчик должен содержать не менее 16 байт.",
                nameof(iv));
        }

        if (delta is not null && delta.Length !=
            CipherModesPrimitives.RandomDeltaBytes)
        {
            throw new ArgumentException(
                "Дельта Random Delta должна иметь длину 8 байт.",
                nameof(delta));
        }

        byte[] output = new byte[input.Length];
        byte[] counter = iv.AsSpan(
            0,
            CipherModesPrimitives.BlockSizeBytes).ToArray();
        int blockSize = cipher.BlockSizeBytes;
        int blockCount = input.Length / blockSize;

        for (int blockNumber = 0; blockNumber < blockCount; blockNumber++)
        {
            int offset = blockNumber * blockSize;
            byte[] encryptedCounter = CipherModesPrimitives.TransformBlock(
                cipher,
                counter,
                true);
            byte[] inputBlock = input.AsSpan(offset, blockSize).ToArray();
            byte[] transformed = CipherModesPrimitives.Xor(
                inputBlock,
                encryptedCounter);
            transformed.CopyTo(output, offset);

            if (blockNumber + 1 < blockCount)
            {
                if (delta is null)
                {
                    CipherModesPrimitives.AddBigEndianValue(counter, 1);
                }
                else
                {
                    CipherModesPrimitives.AddBigEndianValue(counter, delta);
                }
            }
        }

        return output;
    }
}
