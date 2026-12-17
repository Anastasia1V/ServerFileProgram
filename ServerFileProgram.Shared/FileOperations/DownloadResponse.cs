namespace ServerFileProgram.Shared.FileOperations;

public sealed record DownloadResponse(
	FileInfoResponse Metadata,
	byte[] Ciphertext);
