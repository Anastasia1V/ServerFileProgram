using ServerFileProgram.Client.Ciphers;
using ServerFileProgram.Client.Modes;
using ServerFileProgram.Client.Paddings;

namespace ServerFileProgram.Client.Cryptography;

internal static class PaddingsPrimitives
{
    internal const int BlockSizeBytes = 16;

    internal static int GetPaddingLength(int dataLength)
    {
        int remainder = dataLength % BlockSizeBytes;
        int paddingLength = BlockSizeBytes - remainder;
        return paddingLength;
    }

    internal static void ValidateAlignedData(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (data.Length % BlockSizeBytes != 0)
        {
            throw new InvalidDataException(
                "Размер расшифрованных данных не кратен размеру блока.");
        }
    }

    internal static int ValidateOriginalSize(
        byte[] data,
        long originalSizeBytes)
    {
        ArgumentNullException.ThrowIfNull(data);
        ValidateAlignedData(data);

        if (originalSizeBytes < 0 || originalSizeBytes > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(originalSizeBytes));
        }

        if (originalSizeBytes > data.Length)
        {
            throw new InvalidDataException(
                "Исходный размер превышает расшифрованные данные.");
        }

        return (int)originalSizeBytes;
    }

    internal static int ReadPaddingLength(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        ValidateAlignedData(data);

        if (data.Length == 0)
        {
            throw new InvalidDataException(
                "Отсутствуют данные с закодированной набивкой.");
        }

        int paddingLength = data[^1];
        if (paddingLength < 1 || paddingLength > BlockSizeBytes)
        {
            throw new InvalidDataException("Некорректная длина набивки.");
        }

        if (paddingLength > data.Length)
        {
            throw new InvalidDataException(
                "Длина набивки превышает данные.");
        }

        return paddingLength;
    }

    internal static byte[] CopyWithoutPadding(
        byte[] data,
        int paddingLength,
        long originalSizeBytes)
    {
        ArgumentNullException.ThrowIfNull(data);
        ValidateOriginalSize(data, originalSizeBytes);

        int originalLength = data.Length - paddingLength;
        if (originalLength != originalSizeBytes)
        {
            throw new InvalidDataException(
                "Исходный размер не совпадает с размером "
                + "после снятия набивки.");
        }

        return data.AsSpan(0, originalLength).ToArray();
    }
}
