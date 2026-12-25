using ServerFileProgram.Client.Cryptography;
using System.Security.Cryptography;

namespace ServerFileProgram.Client.Ciphers;

public sealed class CipherMagenta : IBlockCipher
{
    private const int CipherBlockSizeBytes = 16;
    private const int HalfBlockSizeBytes = 8;
    private const int ShortRoundCount = 6;
    private const int LongRoundCount = 8;
    private const int FieldReductionPolynomial = 0x0165;
    private const int TransformRepetitionCount = 4;
    private const int RoundFunctionIterationCount = 3;

    private static readonly byte[] ExponentTable = CreateExponentTable();
    private byte[][]? _roundKeys;

    public int BlockSizeBytes => CipherBlockSizeBytes;

    public void SetKey(byte[] key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!IsSupportedKeySize(key.Length))
        {
            throw new ArgumentException(
                "Ключ MAGENTA должен иметь длину 16, 24 или 32 байта.",
                nameof(key));
        }
        Dispose();
        int keyPartCount = key.Length / HalfBlockSizeBytes;
        int rounds;
        if (keyPartCount == 4)
        {
            rounds = LongRoundCount;
        }
        else
        {
            rounds = ShortRoundCount;
        }
        int[] keyOrder = GetKeyOrder(keyPartCount);
        _roundKeys = new byte[rounds][];
        for (int round = 0; round < rounds; round++)
        {
            byte[] roundKey = new byte[HalfBlockSizeBytes];
            int sourceOffset = keyOrder[round] * HalfBlockSizeBytes;
            Array.Copy(key, sourceOffset, roundKey, 0, roundKey.Length);
            _roundKeys[round] = roundKey;
        }
    }

    public byte[] EncryptBlock(byte[] block)
    {
        ValidateBlock(block);
        byte[][] roundKeys = GetRoundKeys();
        byte[] left = block.AsSpan(0, HalfBlockSizeBytes).ToArray();
        byte[] right = block.AsSpan(HalfBlockSizeBytes).ToArray();
        for (int round = 0; round < roundKeys.Length; round++)
        {
            byte[] source;
            if (round % 2 == 0)
            {
                source = right;
            }
            else
            {
                source = left;
            }
            byte[] functionInput = Concatenate(source, roundKeys[round]);
            byte[] functionResult = ApplyRoundFunction(functionInput);
            byte[] target;
            if (round % 2 == 0)
            {
                target = left;
            }
            else
            {
                target = right;
            }
            XorInPlace(target, functionResult);
        }
        return Concatenate(left, right);
    }

    public byte[] DecryptBlock(byte[] block)
    {
        ValidateBlock(block);
        byte[][] roundKeys = GetRoundKeys();
        byte[] left = block.AsSpan(HalfBlockSizeBytes).ToArray();
        byte[] right = block.AsSpan(0, HalfBlockSizeBytes).ToArray();
        for (int round = 0; round < roundKeys.Length; round++)
        {
            byte[] source;
            if (round % 2 == 0)
            {
                source = right;
            }
            else
            {
                source = left;
            }
            byte[] functionInput = Concatenate(source, roundKeys[round]);
            byte[] functionResult = ApplyRoundFunction(functionInput);
            byte[] target;
            if (round % 2 == 0)
            {
                target = left;
            }
            else
            {
                target = right;
            }
            XorInPlace(target, functionResult);
        }
        return Concatenate(right, left);
    }

    public void Dispose()
    {
        if (_roundKeys is null)
        {
            return;
        }
        foreach (byte[] roundKey in _roundKeys)
        {
            CryptographicOperations.ZeroMemory(roundKey);
        }
        _roundKeys = null;
    }

    private static bool IsSupportedKeySize(int size)
    {
        return size == 16 || size == 24 || size == 32;
    }

    private static int[] GetKeyOrder(int keyPartCount)
    {
        if (keyPartCount == 2)
        {
            return [0, 0, 1, 1, 0, 0];
        }
        if (keyPartCount == 3)
        {
            return [0, 1, 2, 2, 1, 0];
        }
        return [0, 1, 2, 3, 3, 2, 1, 0];
    }

    private static byte[] CreateExponentTable()
    {
        byte[] table = new byte[256];
        int value = 1;
        for (int index = 0; index < 255; index++)
        {
            table[index] = (byte)value;
            value <<= 1;
            if ((value & 0x100) != 0)
            {
                value ^= FieldReductionPolynomial;
            }
        }
        table[255] = 0;
        return table;
    }

    private static byte[] ApplyRoundFunction(byte[] input)
    {
        byte[] current = ApplyTransform(input);
        for (int iteration = 1; iteration < RoundFunctionIterationCount;
             iteration++)
        {
            byte[] shuffled = Shuffle(current);
            byte[] mixed = Xor(input, shuffled);
            current = ApplyTransform(mixed);
        }
        byte[] finalState = Shuffle(current);
        return finalState.AsSpan(0, HalfBlockSizeBytes).ToArray();
    }

    private static byte[] ApplyTransform(byte[] input)
    {
        byte[] current = (byte[])input.Clone();
        for (int iteration = 0; iteration < TransformRepetitionCount;
             iteration++)
        {
            current = ApplyPermutation(current);
        }
        return current;
    }

    private static byte[] ApplyPermutation(byte[] input)
    {
        byte[] output = new byte[CipherBlockSizeBytes];
        for (int index = 0; index < HalfBlockSizeBytes; index++)
        {
            byte first = input[index];
            byte second = input[index + HalfBlockSizeBytes];
            output[index * 2] = ApplyA(first, second);
            output[index * 2 + 1] = ApplyA(second, first);
        }
        return output;
    }

    private static byte ApplyA(byte first, byte second)
    {
        return ExponentTable[first ^ ExponentTable[second]];
    }

    private static byte[] Shuffle(byte[] input)
    {
        byte[] output = new byte[input.Length];
        int outputIndex = 0;
        for (int index = 0; index < input.Length; index += 2)
        {
            output[outputIndex] = input[index];
            outputIndex++;
        }
        for (int index = 1; index < input.Length; index += 2)
        {
            output[outputIndex] = input[index];
            outputIndex++;
        }
        return output;
    }

    private static byte[] Xor(byte[] first, byte[] second)
    {
        if (first.Length != second.Length)
        {
            throw new ArgumentException(
                "Размеры массивов для XOR должны совпадать.");
        }
        byte[] result = new byte[first.Length];
        for (int index = 0; index < first.Length; index++)
        {
            result[index] = (byte)(first[index] ^ second[index]);
        }
        return result;
    }

    private static void XorInPlace(byte[] target, byte[] value)
    {
        if (target.Length != value.Length)
        {
            throw new ArgumentException(
                "Размеры массивов для XOR должны совпадать.");
        }
        for (int index = 0; index < target.Length; index++)
        {
            target[index] ^= value[index];
        }
    }

    private static byte[] Concatenate(byte[] first, byte[] second)
    {
        byte[] result = new byte[first.Length + second.Length];
        Array.Copy(first, 0, result, 0, first.Length);
        Array.Copy(second, 0, result, first.Length, second.Length);
        return result;
    }

    private void ValidateBlock(byte[] block)
    {
        ArgumentNullException.ThrowIfNull(block);
        if (block.Length != BlockSizeBytes)
        {
            throw new ArgumentException(
                "Размер блока MAGENTA должен составлять 16 байт.",
                nameof(block));
        }
    }

    private byte[][] GetRoundKeys()
    {
        if (_roundKeys is null)
        {
            throw new InvalidOperationException(
                "Ключ MAGENTA не был установлен.");
        }
        return _roundKeys;
    }
}
