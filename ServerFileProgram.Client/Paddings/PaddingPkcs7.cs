using ServerFileProgram.Client.Cryptography;

namespace ServerFileProgram.Client.Paddings;

internal static class PaddingPkcs7
{
    internal static byte[] Add(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);

        int paddingLength = PaddingsPrimitives.GetPaddingLength(data.Length);
        byte[] result = new byte[data.Length + paddingLength];

        Array.Copy(data, result, data.Length);
        for (int index = data.Length; index < result.Length; index++)
        {
            result[index] = (byte)paddingLength;
        }

        return result;
    }

    internal static byte[] Remove(byte[] data, long originalSizeBytes)
    {
        ArgumentNullException.ThrowIfNull(data);
        PaddingsPrimitives.ValidateOriginalSize(data, originalSizeBytes);
        int paddingLength = PaddingsPrimitives.ReadPaddingLength(data);
        int firstPaddingIndex = data.Length - paddingLength;

        for (int index = firstPaddingIndex; index < data.Length; index++)
        {
            if (data[index] != paddingLength)
            {
                throw new InvalidDataException(
                    "Некорректная набивка PKCS7.");
            }
        }

        return PaddingsPrimitives.CopyWithoutPadding(
            data,
            paddingLength,
            originalSizeBytes);
    }
}
