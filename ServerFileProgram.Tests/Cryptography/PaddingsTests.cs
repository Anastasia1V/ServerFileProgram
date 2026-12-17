using ServerFileProgram.Client.Cryptography;
using ServerFileProgram.Shared.Types;

namespace ServerFileProgram.Tests.Cryptography;

public sealed class PaddingsTests
{
    [Fact]
    public void PaddingZeros_PreservesTrailingZeroBytesUsingOriginalSize()
    {
        byte[] plaintext = [0x11, 0x22, 0x00, 0x00, 0x00];
        byte[] padded = PaddingsProcessor.AddPadding(
            plaintext,
            PaddingType.Zeros);
        byte[] restored = PaddingsProcessor.RemovePadding(
            padded,
            PaddingType.Zeros,
            plaintext.LongLength);

        Assert.Equal(16, padded.Length);
        Assert.Equal(plaintext, restored);
        Assert.Equal(plaintext.Length, restored.Length);
    }

    [Fact]
    public void PaddingZeros_DoesNotAddPaddingToWholeBlocks()
    {
        byte[] plaintext = Enumerable.Range(0, 32)
            .Select(value => (byte)value)
            .ToArray();
        byte[] padded = PaddingsProcessor.AddPadding(
            plaintext,
            PaddingType.Zeros);

        Assert.Equal(32, padded.Length);
        Assert.Equal(
            plaintext,
            PaddingsProcessor.RemovePadding(
                padded,
                PaddingType.Zeros,
                plaintext.LongLength));
    }

    [Fact]
    public void PaddingZeros_OneByteInputAddsFifteenBytes()
    {
        byte[] plaintext = [0xA5];
        byte[] padded = PaddingsProcessor.AddPadding(
            plaintext,
            PaddingType.Zeros);

        Assert.Equal(16, padded.Length);
        Assert.Equal(15, padded.Length - plaintext.Length);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(17)]
    [InlineData(31)]
    [InlineData(32)]
    [InlineData(33)]
    public void PaddingZeros_RestoredLengthEqualsOriginalLength(int length)
    {
        byte[] plaintext = new byte[length];
        new Random(1234).NextBytes(plaintext);
        byte[] padded = PaddingsProcessor.AddPadding(
            plaintext,
            PaddingType.Zeros);
        byte[] restored = PaddingsProcessor.RemovePadding(
            padded,
            PaddingType.Zeros,
            length);

        Assert.Equal(length, restored.Length);
        Assert.Equal(plaintext, restored);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(17)]
    public void AnsiX923_UsesZeroBytesAndFinalLengthByte(int inputLength)
    {
        byte[] plaintext = new byte[inputLength];
        byte[] padded = PaddingsProcessor.AddPadding(
            plaintext,
            PaddingType.AnsiX923);
        int paddingLength = padded[^1];

        Assert.InRange(paddingLength, 1, 16);
        for (int index = padded.Length - paddingLength;
             index < padded.Length - 1;
             index++)
        {
            Assert.Equal(0, padded[index]);
        }

        Assert.Equal(inputLength, PaddingsProcessor.RemovePadding(
            padded,
            PaddingType.AnsiX923,
            inputLength).Length);
    }
}
