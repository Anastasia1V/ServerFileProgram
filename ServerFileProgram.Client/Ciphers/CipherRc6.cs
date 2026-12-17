using ServerFileProgram.Client.Cryptography;
using System.Buffers.Binary;
using System.Numerics;


namespace ServerFileProgram.Client.Ciphers;

public sealed class CipherRc6 : IBlockCipher
{
    // RC6 AES proposal (Rivest et al., 1998): w = 32.
    private const int Rc6WordSize = 32;
    private const int Rc6BlockWordCount = 4;
    private const int Rc6BlockSizeBits = Rc6BlockWordCount * Rc6WordSize;
    private const int Rc6BlockSizeBytes = Rc6BlockSizeBits / 8;
    private const int Rc6RotationBits = 5;
    private const uint Rc6Pw32 = 0xB7E15163;
    private const uint Rc6Qw32 = 0x9E3779B9;
    private const int MinimumRoundCount = 1;
    private const int MaximumRoundCount = 255;

    private readonly int _rounds;
    private uint[]? _roundKeys;

    public CipherRc6(int rounds = 20)
    {
        if (rounds < MinimumRoundCount || rounds > MaximumRoundCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rounds),
                "Количество раундов RC6 должно быть от 1 до 255.");
        }

        _rounds = rounds;
    }

    public int BlockSizeBytes => Rc6BlockSizeBytes;

    public void SetKey(byte[] key)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (key.Length != 16 && key.Length != 24 && key.Length != 32)
        {
            throw new ArgumentException(
                "Ключ RC6 должен иметь длину 16, 24 или 32 байта.",
                nameof(key));
        }

        if (_roundKeys is not null)
        {
            Array.Clear(_roundKeys);
        }

        int wordCount = (key.Length + 3) / 4;
        uint[] keyWords = new uint[wordCount];

        for (int index = 0; index < key.Length; index++)
        {
            int wordIndex = index / 4;
            int shift = (index % 4) * 8;
            keyWords[wordIndex] |= (uint)key[index] << shift;
        }

        int scheduleLength = 2 * _rounds + 4;
        uint[] schedule = new uint[scheduleLength];
        schedule[0] = Rc6Pw32;

        for (int index = 1; index < schedule.Length; index++)
        {
            schedule[index] = unchecked(schedule[index - 1] + Rc6Qw32);
        }

        uint a = 0;
        uint b = 0;
        int scheduleIndex = 0;
        int keyIndex = 0;
        int mixingCount = 3 * Math.Max(schedule.Length, keyWords.Length);

        for (int index = 0; index < mixingCount; index++)
        {
            a = schedule[scheduleIndex] = RotateLeft(
                unchecked(schedule[scheduleIndex] + a + b), 3);
            b = keyWords[keyIndex] = RotateLeft(
                unchecked(keyWords[keyIndex] + a + b),
                (int)unchecked(a + b));

            scheduleIndex++;
            if (scheduleIndex == schedule.Length)
            {
                scheduleIndex = 0;
            }

            keyIndex++;
            if (keyIndex == keyWords.Length)
            {
                keyIndex = 0;
            }
        }

        _roundKeys = schedule;
    }

    public byte[] EncryptBlock(byte[] block)
    {
        ValidateBlock(block);
        uint[] schedule = GetRoundKeys();

        uint a = BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(0, 4));
        uint b = BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(4, 4));
        uint c = BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(8, 4));
        uint d = BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(12, 4));

        b = unchecked(b + schedule[0]);
        d = unchecked(d + schedule[1]);

        for (int round = 1; round <= _rounds; round++)
        {
            uint t = RotateLeft(
                unchecked(b * unchecked(2 * b + 1)),
                Rc6RotationBits);
            uint u = RotateLeft(
                unchecked(d * unchecked(2 * d + 1)),
                Rc6RotationBits);

            a = unchecked(RotateLeft(a ^ t, (int)u) + schedule[2 * round]);
            c = unchecked(RotateLeft(c ^ u, (int)t)
                + schedule[2 * round + 1]);

            uint previousA = a;
            a = b;
            b = c;
            c = d;
            d = previousA;
        }

        a = unchecked(a + schedule[2 * _rounds + 2]);
        c = unchecked(c + schedule[2 * _rounds + 3]);

        return WriteBlock(a, b, c, d);
    }

    public byte[] DecryptBlock(byte[] block)
    {
        ValidateBlock(block);
        uint[] schedule = GetRoundKeys();

        uint a = BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(0, 4));
        uint b = BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(4, 4));
        uint c = BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(8, 4));
        uint d = BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(12, 4));

        a = unchecked(a - schedule[2 * _rounds + 2]);
        c = unchecked(c - schedule[2 * _rounds + 3]);

        for (int round = _rounds; round >= 1; round--)
        {
            uint previousD = d;
            d = c;
            c = b;
            b = a;
            a = previousD;

            uint u = RotateLeft(
                unchecked(d * unchecked(2 * d + 1)),
                Rc6RotationBits);
            uint t = RotateLeft(
                unchecked(b * unchecked(2 * b + 1)),
                Rc6RotationBits);

            c = RotateRight(
                unchecked(c - schedule[2 * round + 1]),
                (int)t) ^ u;
            a = RotateRight(
                unchecked(a - schedule[2 * round]),
                (int)u) ^ t;
        }

        d = unchecked(d - schedule[1]);
        b = unchecked(b - schedule[0]);

        return WriteBlock(a, b, c, d);
    }

    public void Dispose()
    {
        if (_roundKeys is null)
        {
            return;
        }

        Array.Clear(_roundKeys);
        _roundKeys = null;
    }

    private static uint RotateLeft(uint value, int shift)
    {
        int normalizedShift = shift & (Rc6WordSize - 1);
        return BitOperations.RotateLeft(value, normalizedShift);
    }

    private static uint RotateRight(uint value, int shift)
    {
        int normalizedShift = shift & (Rc6WordSize - 1);
        return BitOperations.RotateRight(value, normalizedShift);
    }

    private static byte[] WriteBlock(uint a, uint b, uint c, uint d)
    {
        byte[] result = new byte[Rc6BlockSizeBytes];
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(0, 4), a);
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(4, 4), b);
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(8, 4), c);
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(12, 4), d);
        return result;
    }

    private void ValidateBlock(byte[] block)
    {
        ArgumentNullException.ThrowIfNull(block);

        if (block.Length != Rc6BlockSizeBytes)
        {
            throw new ArgumentException(
                "Размер блока RC6 должен составлять 16 байт.",
                nameof(block));
        }
    }

    private uint[] GetRoundKeys()
    {
        if (_roundKeys is null)
        {
            throw new InvalidOperationException(
                "Ключ RC6 не был установлен.");
        }

        return _roundKeys;
    }
}
