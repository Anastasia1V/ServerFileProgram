using ServerFileProgram.Client.Ciphers;
using ServerFileProgram.Client.Modes;
using ServerFileProgram.Client.Paddings;

namespace ServerFileProgram.Client.Cryptography;

internal static class CipherModesPrimitives
{
    internal const int BlockSizeBytes = 16;
    internal const int RandomDeltaBytes = 8;
    internal const int RandomDeltaIvSize =
        BlockSizeBytes + RandomDeltaBytes;

    internal static void ValidateAlignedInput(
        byte[] input,
        IBlockCipher cipher)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cipher);

        int blockSize = cipher.BlockSizeBytes;
        if (blockSize != BlockSizeBytes)
        {
            throw new ArgumentException(
                "Поддерживается размер блока 16 байт.",
                nameof(cipher));
        }

        if (input.Length % blockSize != 0)
        {
            throw new ArgumentException(
                "Длина данных должна быть кратна размеру блока.",
                nameof(input));
        }
    }

    internal static void ValidateInitializationVector(
        ServerFileProgram.Shared.Types.ModeType mode,
        byte[]? iv)
    {
        if (mode != ServerFileProgram.Shared.Types.ModeType.Ecb
            && iv is null)
        {
            throw new ArgumentNullException(nameof(iv));
        }

        if (mode == ServerFileProgram.Shared.Types.ModeType.Ecb)
        {
            if (iv is not null)
            {
                throw new ArgumentException(
                    "Для ECB IV должен отсутствовать.",
                    nameof(iv));
            }

            return;
        }

        if (iv is null)
        {
            throw new ArgumentNullException(nameof(iv));
        }

        int expectedLength = BlockSizeBytes;
        if (mode ==
            ServerFileProgram.Shared.Types.ModeType.RandomDelta)
        {
            expectedLength = RandomDeltaIvSize;
        }

        if (iv.Length != expectedLength)
        {
            throw new ArgumentException(
                "Некорректная длина вектора инициализации.",
                nameof(iv));
        }

        if (mode ==
                ServerFileProgram.Shared.Types.ModeType.RandomDelta
            && (iv[^1] & 1) == 0)
        {
            throw new ArgumentException(
                "Дельта Random Delta должна быть нечётной.",
                nameof(iv));
        }
    }

    internal static byte[] Xor(byte[] first, byte[] second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        if (first.Length != second.Length)
        {
            throw new ArgumentException(
                "Длины массивов для XOR должны совпадать.");
        }

        byte[] result = new byte[first.Length];

        for (int index = 0; index < first.Length; index++)
        {
            result[index] = (byte)(first[index] ^ second[index]);
        }

        return result;
    }

    internal static byte[] TransformBlock(
        IBlockCipher cipher,
        byte[] block,
        bool encrypt)
    {
        ArgumentNullException.ThrowIfNull(cipher);
        ArgumentNullException.ThrowIfNull(block);

        byte[] transformed;
        if (encrypt)
        {
            transformed = cipher.EncryptBlock(block);
        }
        else
        {
            transformed = cipher.DecryptBlock(block);
        }

        if (transformed.Length != cipher.BlockSizeBytes)
        {
            throw new InvalidOperationException(
                "Алгоритм вернул блок неверной длины.");
        }

        return transformed;
    }

    internal static void AddBigEndianValue(
        byte[] counter,
        int value)
    {
        ArgumentNullException.ThrowIfNull(counter);

        int carry = value;

        for (int index = counter.Length - 1; index >= 0; index--)
        {
            if (carry == 0)
            {
                break;
            }

            int sum = counter[index] + carry;
            counter[index] = (byte)sum;
            carry = sum >> 8;
        }
    }

    internal static void AddBigEndianValue(
        byte[] counter,
        byte[] value)
    {
        ArgumentNullException.ThrowIfNull(counter);
        ArgumentNullException.ThrowIfNull(value);

        int carry = 0;
        int valueStart = counter.Length - value.Length;

        for (int index = counter.Length - 1; index >= 0; index--)
        {
            int valueIndex = index - valueStart;
            int valueByte = 0;

            if (valueIndex >= 0)
            {
                valueByte = value[valueIndex];
            }

            int sum = counter[index] + valueByte + carry;
            counter[index] = (byte)sum;
            carry = sum >> 8;
        }
    }
}
