using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

internal static class HttpHelper
{
	private const int MaxHeaderBytes = 64 * 1024;
	private static readonly byte[] HeaderTerminator = "\r\n\r\n"u8.ToArray();

	public static async Task<byte[]?> ReadHeaderBytesAsync(Stream stream)
	{
		using MemoryStream buffer = new MemoryStream();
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
		StringBuilder sb = new StringBuilder();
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

	public static (string Method, string Target, string Version) ParseRequestLine(string line)
	{
		string[] parts = line.Split(' ', 3);
		if (parts.Length != 3)
		{
			return (parts.ElementAtOrDefault(0) ?? string.Empty, parts.ElementAtOrDefault(1) ?? string.Empty, "HTTP/1.1");
		}
		return (parts[0], parts[1], parts[2]);
	}

	public static List<(string Name, string Value)> ParseHeaderLines(IEnumerable<string> lines)
	{
		List<(string, string)> result = new List<(string, string)>();
		foreach (string line in lines)
		{
			int colonIndex = line.IndexOf(':');
			if (colonIndex >= 0)
			{
				result.Add((line[..colonIndex].Trim(), line[(colonIndex + 1)..].Trim()));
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
				sb.Append(name).Append(": ").Append(value).Append("\r\n");
			}
		}
	}

	public static bool IsSuccessStatusLine(string statusLine)
	{
		string[] parts = statusLine.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
		return parts.Length >= 2 &&
			parts[0].StartsWith("HTTP/", StringComparison.OrdinalIgnoreCase) &&
			parts[1] == "200";
	}
}
