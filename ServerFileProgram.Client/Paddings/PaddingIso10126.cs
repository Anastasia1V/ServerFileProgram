using ServerFileProgram.Client.Cryptography;
using System.Security.Cryptography;


namespace ServerFileProgram.Client.Paddings;

internal static class PaddingIso10126
{
    internal static byte[] Add(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);

        int paddingLength = PaddingsPrimitives.GetPaddingLength(data.Length);
        byte[] result = new byte[data.Length + paddingLength];
        Array.Copy(data, result, data.Length);

        int randomLength = paddingLength - 1;
        if (randomLength > 0)
        {
            RandomNumberGenerator.Fill(
                result.AsSpan(data.Length, randomLength));
        }

        result[^1] = (byte)paddingLength;
        return result;
    }

    internal static byte[] Remove(byte[] data, long originalSizeBytes)
    {
        ArgumentNullException.ThrowIfNull(data);
        PaddingsPrimitives.ValidateOriginalSize(data, originalSizeBytes);
        int paddingLength = PaddingsPrimitives.ReadPaddingLength(data);
        return PaddingsPrimitives.CopyWithoutPadding(
            data,
            paddingLength,
            originalSizeBytes);
    }
}
