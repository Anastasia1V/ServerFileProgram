using ServerFileProgram.Client.Ciphers;

namespace ServerFileProgram.Tests.Cryptography;

public sealed class MagentaTests
{
    [Theory]
    [InlineData(
        "fffefdfcfbfaf9f8f7f6f5f4f3f2f1f0",
        "000102030405060708090a0b0c0d0e0f",
        "0909105491f0ef3d363eae828a504e2b")]
    [InlineData(
        "00000000000000000000000000000000",
        "00000000000000000000000000000000",
        "ca7d2b729ff35fbd75e8c72e8049f7d4")]
    [InlineData(
        "00000000000000000000000000000000",
        "80000000000000000000000000000000",
        "f6b50c496e9a97abe925da2e7c891974")]
    [InlineData(
        "80000000000000000000000000000000",
        "00000000000000000000000000000000",
        "d923ff2b95212ca5581693f71137aafa")]
    [InlineData(
        "40000000000000000000000000000000",
        "00000000000000000000000000000000",
        "462e3204fcee82beae4fa8cb66696502")]
    [InlineData(
        "000000000000000000000000000000000000000000000000",
        "00000000000000000000000000000000",
        "ca7d2b729ff35fbd75e8c72e8049f7d4")]
    [InlineData(
        "800000000000000000000000000000000000000000000000",
        "00000000000000000000000000000000",
        "588ebee01ddf366998f50d3ff58beaec")]
    [InlineData(
        "0000000000000000000000000000000000000000000000000000000000000000",
        "00000000000000000000000000000000",
        "f0f66c085c77ca9433c95e0300c71891")]
    [InlineData(
        "8000000000000000000000000000000000000000000000000000000000000000",
        "00000000000000000000000000000000",
        "9a199e39c2df1f1c17cea243f8e5147e")]

    public void EncryptBlock_MatchesMagentaVector(
        string userKey, string plainText, string cipherText)
    {
        AssertVector(userKey, plainText, cipherText);
    }

    private static void AssertVector(
        string userKey, string plainText, string cipherText)
    {
        byte[] key = Convert.FromHexString(userKey);
        byte[] text = Convert.FromHexString(plainText);
        byte[] expectedCipherText = Convert.FromHexString(cipherText);
        using CipherMagenta cipher = new();
        cipher.SetKey(key);
        byte[] actualCipherText = cipher.EncryptBlock(text);
        byte[] actualPlainText = cipher.DecryptBlock(actualCipherText);
        Assert.Equal(expectedCipherText, actualCipherText);
        Assert.Equal(text, actualPlainText);
    }
}
