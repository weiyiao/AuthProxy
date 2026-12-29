using System.Text;

internal static class HttpHelper
{
	private const int MaxHeaderBytes = 64 * 1024;
	private static ReadOnlySpan<byte> HeaderTerminator => "\r\n\r\n"u8;

	public static async Task<byte[]?> ReadHeaderBytesAsync(Stream stream)
	{
		using MemoryStream buffer = new();
		byte[] single = new byte[1];
		int matchCount = 0;

		while (true)
		{
			if (await stream.ReadAsync(single) == 0)
			{
				return buffer.Length == 0 ? null : buffer.ToArray();
			}
			if (buffer.Length >= MaxHeaderBytes)
			{
				throw new InvalidDataException($"HTTP 標頭超過上限 ({MaxHeaderBytes} bytes)");
			}

			byte b = single[0];
			buffer.WriteByte(b);
			matchCount = b == HeaderTerminator[matchCount]
				? matchCount + 1
				: (b == HeaderTerminator[0] ? 1 : 0);

			if (matchCount == HeaderTerminator.Length)
			{
				return buffer.ToArray();
			}
		}
	}

	public static async Task<string> ReadLineAsync(Stream stream)
	{
		StringBuilder sb = new();
		byte[] single = new byte[1];

		while (await stream.ReadAsync(single) != 0)
		{
			if (single[0] == '\n')
			{
				if (sb.Length > 0 && sb[^1] == '\r')
				{
					sb.Length--;
				}
				break;
			}
			sb.Append((char)single[0]);
		}
		return sb.ToString();
	}

	public static (string Method, string Target, string Version) ParseRequestLine(string line) =>
		line.Split(' ', 3) switch
		{
			[var method, var target, var version] => (method, target, version),
			var parts => (parts.ElementAtOrDefault(0) ?? string.Empty, parts.ElementAtOrDefault(1) ?? string.Empty, "HTTP/1.1")
		};

	public static List<(string Name, string Value)> ParseHeaderLines(IEnumerable<string> lines)
	{
		List<(string, string)> result = [];
		foreach (string line in lines)
		{
			if (line.IndexOf(':') is >= 0 and int idx)
			{
				result.Add((line[..idx].Trim(), line[(idx + 1)..].Trim()));
			}
		}
		return result;
	}

	public static string? GetHeader(List<(string Name, string Value)> headers, string name)
	{
		foreach (var (headerName, value) in headers)
		{
			if (string.Equals(headerName, name, StringComparison.OrdinalIgnoreCase))
			{
				return value;
			}
		}
		return null;
	}

	public static void AppendPassthroughHeaders(StringBuilder sb, List<(string Name, string Value)> headers)
	{
		foreach (var (name, value) in headers)
		{
			if (!string.Equals(name, "Proxy-Authorization", StringComparison.OrdinalIgnoreCase) &&
				!string.Equals(name, "Proxy-Connection", StringComparison.OrdinalIgnoreCase))
			{
				sb.Append($"{name}: {value}\r\n");
			}
		}
	}

	public static bool IsSuccessStatusLine(string statusLine) =>
		statusLine.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries) is [var proto, "200", ..] &&
		proto.StartsWith("HTTP/", StringComparison.OrdinalIgnoreCase);
}
