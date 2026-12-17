namespace ServerFileProgram.Shared.Types;

public static class CipherMapper
{
	public static string ToCode(AlgorithmType algorithm)
	{
		if (algorithm == AlgorithmType.Magenta)
		{
			return "MAGENTA";
		}

		if (algorithm == AlgorithmType.Rc6)
		{
			return "RC6";
		}

		throw new ArgumentOutOfRangeException(nameof(algorithm));
	}

	public static string ToCode(ModeType mode)
	{
		if (mode == ModeType.RandomDelta)
		{
			return "RANDOM_DELTA";
		}

		return mode.ToString().ToUpperInvariant();
	}

	public static string ToCode(PaddingType padding)
	{
		if (padding == PaddingType.AnsiX923)
		{
			return "ANSI_X923";
		}

		return padding.ToString().ToUpperInvariant();
	}

	public static bool TryParseAlgorithm(
		string? value,
		out AlgorithmType algorithm)
	{
		algorithm = AlgorithmType.Magenta;

		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}

		if (string.Equals(value, "MAGENTA", StringComparison.OrdinalIgnoreCase))
		{
			algorithm = AlgorithmType.Magenta;
			return true;
		}

		if (string.Equals(value, "RC6", StringComparison.OrdinalIgnoreCase))
		{
			algorithm = AlgorithmType.Rc6;
			return true;
		}

		return false;
	}

	public static bool TryParseMode(
		string? value,
		out ModeType mode)
	{
		mode = ModeType.Ecb;

		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}

		string normalized = Normalize(value);

		foreach (ModeType candidate in Enum.GetValues<ModeType>())
		{
			if (string.Equals(
					candidate.ToString(),
					normalized,
					StringComparison.OrdinalIgnoreCase))
			{
				mode = candidate;
				return true;
			}
		}

		return false;
	}

	public static bool TryParsePadding(
		string? value,
		out PaddingType padding)
	{
		padding = PaddingType.Zeros;

		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}

		string normalized = Normalize(value);

		foreach (PaddingType candidate in Enum.GetValues<PaddingType>())
		{
			if (string.Equals(
					candidate.ToString(),
					normalized,
					StringComparison.OrdinalIgnoreCase))
			{
				padding = candidate;
				return true;
			}
		}

		return false;
	}
	private static string Normalize(string value)
	{
		return value.Replace("_", string.Empty)
			.Replace(" ", string.Empty)
			.Replace(".", string.Empty)
			.Replace("#", string.Empty);
	}
}
