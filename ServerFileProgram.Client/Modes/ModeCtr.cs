using ServerFileProgram.Client.Cryptography;

namespace ServerFileProgram.Client.Modes;

internal static class ModeCtr
{
    internal static byte[] Encrypt(
        byte[] input,
        IBlockCipher cipher,
        byte[] iv)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        ArgumentNullException.ThrowIfNull(iv);
        return CounterModesProcessor.Process(input, cipher, iv, null);
    }

    internal static byte[] Decrypt(
        byte[] input,
        IBlockCipher cipher,
        byte[] iv)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);
        ArgumentNullException.ThrowIfNull(iv);
        return CounterModesProcessor.Process(input, cipher, iv, null);
    }
}
