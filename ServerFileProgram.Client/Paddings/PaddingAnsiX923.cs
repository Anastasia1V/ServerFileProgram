using ServerFileProgram.Client.Cryptography;

namespace ServerFileProgram.Client.Paddings;

internal static class PaddingAnsiX923
{
    internal static byte[] Add(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);

        int paddingLength = PaddingsPrimitives.GetPaddingLength(data.Length);
        byte[] result = new byte[data.Length + paddingLength];
        Array.Copy(data, result, data.Length);
        result[^1] = (byte)paddingLength;
        return result;
    }

    internal static byte[] Remove(byte[] data, long originalSizeBytes)
    {
        ArgumentNullException.ThrowIfNull(data);
        PaddingsPrimitives.ValidateOriginalSize(data, originalSizeBytes);
        int paddingLength = PaddingsPrimitives.ReadPaddingLength(data);
        int firstPaddingIndex = data.Length - paddingLength;

        for (int index = firstPaddingIndex; index < data.Length - 1;
             index++)
        {
            if (data[index] != 0)
            {
                throw new InvalidDataException(
                    "Некорректная набивка ANSI X.923.");
            }
        }

        return PaddingsPrimitives.CopyWithoutPadding(
            data,
            paddingLength,
            originalSizeBytes);
    }
}
