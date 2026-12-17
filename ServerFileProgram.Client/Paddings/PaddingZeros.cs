using ServerFileProgram.Client.Cryptography;

namespace ServerFileProgram.Client.Paddings;

internal static class PaddingZeros
{
    internal static byte[] Add(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);

        int remainder = data.Length % PaddingsPrimitives.BlockSizeBytes;
        int paddingLength = 0;

        if (remainder != 0)
        {
            paddingLength = PaddingsPrimitives.BlockSizeBytes - remainder;
        }

        byte[] result = new byte[data.Length + paddingLength];
        Array.Copy(data, result, data.Length);
        return result;
    }

    internal static byte[] Remove(byte[] data, long originalSizeBytes)
    {
        ArgumentNullException.ThrowIfNull(data);
        int originalSize = PaddingsPrimitives.ValidateOriginalSize(
            data,
            originalSizeBytes);
        int paddingLength = data.Length - originalSize;

        if (paddingLength >= PaddingsPrimitives.BlockSizeBytes)
        {
            throw new InvalidDataException(
                "Некорректный размер набивки Zeros.");
        }

        for (int index = originalSize; index < data.Length; index++)
        {
            if (data[index] != 0)
            {
                throw new InvalidDataException(
                    "Набивка Zeros содержит ненулевые байты.");
            }
        }

        return data.AsSpan(0, originalSize).ToArray();
    }
}
