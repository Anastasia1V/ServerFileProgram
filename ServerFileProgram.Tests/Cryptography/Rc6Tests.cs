using ServerFileProgram.Client.Ciphers;

namespace ServerFileProgram.Tests.Cryptography;

public sealed class Rc6Tests
{
    [Theory]
    [InlineData(
        "00000000000000000000000000000000",
        "00000000000000000000000000000000",
        "8FC3A53656B1F778C129DF4E9848A41E")]
    [InlineData(
        "02132435465768798A9BACBDCEDFE0F1",
        "0123456789ABCDEF0112233445566778",
        "524E192F4715C6231F51F6367EA43F18")]
    [InlineData(
        "00000000000000000000000000000000",
        "000000000000000000000000000000000000000000000000",
        "6CD61BCB190B30384E8A3F168690AE82")]
    [InlineData(
        "02132435465768798A9BACBDCEDFE0F1",
        "0123456789ABCDEF0112233445566778899AABBCCDDEEFF0",
        "688329D019E505041E52E92AF95291D4")]
    [InlineData(
        "00000000000000000000000000000000",
        "0000000000000000000000000000000000000000000000000000000000000000",
        "8F5FBD0510D15FA893FA3FDA6E857EC2")]
    [InlineData(
        "02132435465768798A9BACBDCEDFE0F1",
        "0123456789ABCDEF0112233445566778899AABBCCDDEEFF01032547698BADCFE",
        "C8241816F0D7E48920AD16A1674E5D48")]

    public void EncryptBlock_MatchesRc6PdfVector(
        string plainText, string userKey, string cipherText)
    {
        AssertVector(plainText, userKey, cipherText);
    }

    [Fact]
    public void EncryptBlock_MatchesIetfRc6Vector()
    {
        AssertVector(
            "000102030405060708090A0B0C0D0E0F",
            "000102030405060708090A0B0C0D0E0F",
            "3A96F9C7F6755CFE46F00E3DCD5D2A3C");
    }

    private static void AssertVector(
        string plainText, string userKey, string cipherText)
    {
        byte[] text = Convert.FromHexString(plainText);
        byte[] key = Convert.FromHexString(userKey);
        byte[] expectedCipherText = Convert.FromHexString(cipherText);
        using CipherRc6 cipher = new(20);
        cipher.SetKey(key);
        byte[] actualCipherText = cipher.EncryptBlock(text);
        byte[] actualPlainText = cipher.DecryptBlock(actualCipherText);
        Assert.Equal(expectedCipherText, actualCipherText);
        Assert.Equal(text, actualPlainText);
    }
}
