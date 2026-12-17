using ServerFileProgram.Shared.Types;

using ServerFileProgram.Client.Ciphers;
using ServerFileProgram.Client.Modes;
using ServerFileProgram.Client.Paddings;

namespace ServerFileProgram.Client.Cryptography;

public static class PaddingsProcessor
{
    public static byte[] AddPadding(byte[] data, PaddingType padding)
    {
        ArgumentNullException.ThrowIfNull(data);
        ValidatePadding(padding);

        switch (padding)
        {
            case PaddingType.Zeros:
                return PaddingZeros.Add(data);
            case PaddingType.AnsiX923:
                return PaddingAnsiX923.Add(data);
            case PaddingType.Pkcs7:
                return PaddingPkcs7.Add(data);
            case PaddingType.Iso10126:
                return PaddingIso10126.Add(data);
            default:
                throw new ArgumentOutOfRangeException(nameof(padding));
        }
    }

    public static byte[] RemovePadding(
        byte[] data,
        PaddingType padding,
        long originalSizeBytes)
    {
        ArgumentNullException.ThrowIfNull(data);
        ValidatePadding(padding);

        switch (padding)
        {
            case PaddingType.Zeros:
                return PaddingZeros.Remove(data, originalSizeBytes);
            case PaddingType.AnsiX923:
                return PaddingAnsiX923.Remove(data, originalSizeBytes);
            case PaddingType.Pkcs7:
                return PaddingPkcs7.Remove(data, originalSizeBytes);
            case PaddingType.Iso10126:
                return PaddingIso10126.Remove(data, originalSizeBytes);
            default:
                throw new ArgumentOutOfRangeException(nameof(padding));
        }
    }

    private static void ValidatePadding(PaddingType padding)
    {
        if (!Enum.IsDefined(padding))
        {
            throw new ArgumentOutOfRangeException(nameof(padding));
        }
    }
}
