namespace ServerFileProgram.Shared.FileOperations;

public sealed record FileInfoResponse(
	Guid FileId,
	string OriginalName,
	string FilePath,
	long OriginalSizeBytes,
	long CiphertextSizeBytes,
	string Algorithm,
	int KeySizeBytes,
	int Rounds,
	string CipherMode,
	string PaddingMode,
	byte[]? Iv,
	DateTimeOffset CreatedAt);
