using ServerFileProgram.Client.Ciphers;
using ServerFileProgram.Client.Modes;
using ServerFileProgram.Client.Paddings;

namespace ServerFileProgram.Client.Cryptography;

public interface IBlockCipher : IDisposable
{
	int BlockSizeBytes { get; }

	void SetKey(byte[] key);

	byte[] EncryptBlock(byte[] block);

	byte[] DecryptBlock(byte[] block);
}
