using ServerFileProgram.Client.Ciphers;
using ServerFileProgram.Client.Cryptography;

namespace ServerFileProgram.Tests.Cryptography;

public sealed class Rc6Tests
{
    [Fact]
    public void EncryptBlock_MatchesIetfRc6_32_20_16Vector()
    {
        byte[] key = Convert.FromHexString(
            "000102030405060708090A0B0C0D0E0F");
        byte[] plaintext = Convert.FromHexString(
            "000102030405060708090A0B0C0D0E0F");
        byte[] expectedCiphertext = Convert.FromHexString(
            "3A96F9C7F6755CFE46F00E3DCD5D2A3C");

        using CipherRc6 cipher = new(20);
        cipher.SetKey(key);

        byte[] actualCiphertext = cipher.EncryptBlock(plaintext);
        byte[] actualPlaintext = cipher.DecryptBlock(actualCiphertext);

        Assert.Equal(expectedCiphertext, actualCiphertext);
        Assert.Equal(plaintext, actualPlaintext);
    }
}
