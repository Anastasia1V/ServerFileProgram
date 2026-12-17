using ServerFileProgram.Shared.Types;

using ServerFileProgram.Client.Ciphers;
using ServerFileProgram.Client.Modes;
using ServerFileProgram.Client.Paddings;

namespace ServerFileProgram.Client.Cryptography;

public static class CipherResolver
{
    public static IBlockCipher Create(
        AlgorithmType algorithm,
        int rounds)
    {
        if (algorithm == AlgorithmType.Magenta)
        {
            return new CipherMagenta();
        }

        if (algorithm == AlgorithmType.Rc6)
        {
            return new CipherRc6(rounds);
        }

        throw new ArgumentOutOfRangeException(nameof(algorithm));
    }
}
