using ServerFileProgram.Shared.Types;

using ServerFileProgram.Client.Ciphers;
using ServerFileProgram.Client.Modes;
using ServerFileProgram.Client.Paddings;

namespace ServerFileProgram.Client.Cryptography;

public sealed record FileCipherParameters(
	AlgorithmType Algorithm,
	int KeySizeBytes,
	int Rounds,
	ModeType CipherMode,
	PaddingType PaddingMode);
