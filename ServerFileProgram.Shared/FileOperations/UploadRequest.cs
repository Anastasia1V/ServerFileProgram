namespace ServerFileProgram.Shared.FileOperations;

public sealed class UploadRequest
{
	public string? OriginalName { get; set; }
	public long OriginalSizeBytes { get; set; }
	public long CiphertextSizeBytes { get; set; }
	public string? Algorithm { get; set; }
	public int KeySizeBytes { get; set; }
	public int Rounds { get; set; }
	public string? CipherMode { get; set; }
	public string? PaddingMode { get; set; }
	public byte[]? Iv { get; set; }
	public byte[]? Ciphertext { get; set; }
}
