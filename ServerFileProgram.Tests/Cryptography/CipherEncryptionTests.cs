using ServerFileProgram.Client.Ciphers;
using System.Security.Cryptography;
using ServerFileProgram.Client.Cryptography;
using ServerFileProgram.Shared.Types;

namespace ServerFileProgram.Tests.Cryptography;

public sealed class CipherEncryptionTests
{
    [Fact]
    public void AllSupportedParametersAndModes_RoundTrip()
    {
        AlgorithmType[] algorithms =
        [
            AlgorithmType.Magenta,
            AlgorithmType.Rc6
        ];
        int[] keySizes = [16, 24, 32];
        int[] rc6RoundCounts = Enumerable.Range(1, 255).ToArray();
        ModeType[] modes = Enum.GetValues<ModeType>();
        PaddingType[] paddings = Enum.GetValues<PaddingType>();
        byte[] plaintext = RandomNumberGenerator.GetBytes(77);

        foreach (AlgorithmType algorithm in algorithms)
        {
            foreach (int keySize in keySizes)
            {
                int[] roundCounts = [20];
                if (algorithm == AlgorithmType.Magenta)
                {
                    roundCounts =
                    [
                        FileCipherProcessor.GetMagentaRoundCount(
                            keySize)
                    ];
                }
                else
                {
                    roundCounts = rc6RoundCounts;
                }

                foreach (int rounds in roundCounts)
                {
                    foreach (ModeType mode in modes)
                    {
                        foreach (PaddingType padding in paddings)
                        {
                            byte[] key = RandomNumberGenerator.GetBytes(
                                keySize);
                            FileCipherParameters parameters = new(
                                algorithm,
                                keySize,
                                rounds,
                                mode,
                                padding);

                            EncryptionResult encrypted =
                                FileCipherProcessor.Encrypt(
                                    plaintext,
                                    key,
                                    parameters);
                            byte[] decrypted =
                                FileCipherProcessor.Decrypt(
                                    encrypted.Ciphertext,
                                    key,
                                    parameters,
                                    encrypted.Iv,
                                    plaintext.LongLength);

                            Assert.Equal(plaintext, decrypted);
                            CryptographicOperations.ZeroMemory(key);
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void MagentaRoundCount_FollowsOriginalSpecification()
    {
        Assert.Equal(6, FileCipherProcessor.GetMagentaRoundCount(16));
        Assert.Equal(6, FileCipherProcessor.GetMagentaRoundCount(24));
        Assert.Equal(8, FileCipherProcessor.GetMagentaRoundCount(32));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(256)]
    public void Rc6_RejectsRoundCountsOutsideSupportedRange(int rounds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new CipherRc6(rounds));
    }

    [Fact]
    public void CipherModesProcessor_RejectsInvalidInitializationVectors()
    {
        using CipherRc6 cipher = new();
        cipher.SetKey(new byte[16]);
        byte[] block = new byte[16];

        Assert.Throws<ArgumentNullException>(() =>
            CipherModesProcessor.Encrypt(
                block,
                cipher,
                ModeType.Cbc,
                null));
        Assert.Throws<ArgumentException>(() =>
            CipherModesProcessor.Encrypt(
                block,
                cipher,
                ModeType.Ecb,
                new byte[16]));
        Assert.Throws<ArgumentException>(() =>
            CipherModesProcessor.Encrypt(
                block,
                cipher,
                ModeType.RandomDelta,
                new byte[24]));
    }

    [Fact]
    public void NullArguments_AreRejected()
    {
        Assert.Throws<ArgumentNullException>(() =>
            FileCipherProcessor.Encrypt(
                null!,
                new byte[16],
                new FileCipherParameters(
                    AlgorithmType.Rc6,
                    16,
                    20,
                    ModeType.Ecb,
                    PaddingType.Pkcs7)));

        Assert.Throws<ArgumentNullException>(() =>
            FileCipherProcessor.Encrypt(
                new byte[1],
                null!,
                new FileCipherParameters(
                    AlgorithmType.Rc6,
                    16,
                    20,
                    ModeType.Ecb,
                    PaddingType.Pkcs7)));
    }
}
