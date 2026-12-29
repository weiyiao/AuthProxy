using System;
using System.Buffers;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

internal static class StreamCopier
{
	private const int BufferSize = 8192;
	private const long LogReportStep = 65536;

	public static async Task CopyExactAsync(Stream source, Stream destination, long count, bool isUpload = true)
	{
		byte[] buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
		long remaining = count;
		try
		{
			while (remaining > 0)
			{
				int toRead = (int)Math.Min(buffer.Length, remaining);
				int read = await source.ReadAsync(buffer.AsMemory(0, toRead));
				if (read == 0)
				{
					break;
				}
				await destination.WriteAsync(buffer.AsMemory(0, read));
				TrafficStats.AddBytes(isUpload, read);
				remaining -= read;
			}
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(buffer);
		}
	}

	public static async Task CopyToEndAsync(Stream source, Stream destination, bool isUpload)
	{
		byte[] buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
		try
		{
			while (true)
			{
				int read = await source.ReadAsync(buffer);
				if (read <= 0)
				{
					break;
				}
				await destination.WriteAsync(buffer.AsMemory(0, read));
				TrafficStats.AddBytes(isUpload, read);
			}
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(buffer);
		}
	}

	public static async Task CopyChunkedBodyAsync(Stream source, Stream destination, bool isUpload = true)
	{
		while (true)
		{
			string sizeLine = await HttpHelper.ReadLineAsync(source);
			await destination.WriteAsync(Encoding.ASCII.GetBytes(sizeLine + "\r\n"));

			int chunkSize = Convert.ToInt32(sizeLine.Split(';', 2)[0].Trim(), 16);
			if (chunkSize == 0)
			{
				break;
			}

			await CopyExactAsync(source, destination, chunkSize, isUpload);
			string trailing = await HttpHelper.ReadLineAsync(source);
			await destination.WriteAsync(Encoding.ASCII.GetBytes(trailing + "\r\n"));
		}

		string trailer;
		while ((trailer = await HttpHelper.ReadLineAsync(source)).Length > 0)
		{
			await destination.WriteAsync(Encoding.ASCII.GetBytes(trailer + "\r\n"));
		}
		await destination.WriteAsync("\r\n"u8.ToArray());
	}

	public static async Task CopyWithProgressAsync(
		Stream source,
		Stream destination,
		ByteCounter counter,
		long connectionId,
		string target,
		bool isUpload,
		Socket destinationSocket,
		Action<string> log)
	{
		string direction = isUpload ? "上傳" : "下載";
		byte[] buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
		long lastReported = 0L;
		try
		{
			while (true)
			{
				int read = await source.ReadAsync(buffer);
				if (read <= 0)
				{
					break;
				}
				await destination.WriteAsync(buffer.AsMemory(0, read));
				counter.Total += read;
				TrafficStats.AddBytes(isUpload, read);

				if (counter.Total - lastReported >= LogReportStep)
				{
					lastReported = counter.Total;
					log($"#{connectionId} {target} {direction} 累計 {counter.Total} bytes");
				}
			}
		}
		catch
		{
		}
		finally
		{
			ArrayPool<byte>.Shared.Return(buffer);
			try
			{
				destinationSocket.Shutdown(SocketShutdown.Send);
			}
			catch
			{
			}
		}
	}
}
