using System;
using System.Threading;

internal static class TrafficStats
{
	private static readonly object Sync = new object();

	private static readonly string[] SizeUnits = ["B", "KB", "MB", "GB", "TB"];

	private const long RenderIntervalMs = 150;

	private static long _lastRenderTick;

	private static long _uploadBytes;

	private static long _downloadBytes;

	private static int _activeConnections;

	public static bool ShowLog { get; set; }

	public static void ConnectionOpened()
	{
		Interlocked.Increment(ref _activeConnections);
		Render(force: true);
	}

	public static void ConnectionClosed()
	{
		Interlocked.Decrement(ref _activeConnections);
		Render(force: true);
	}

	public static void AddBytes(bool isUpload, int count)
	{
		if (isUpload)
		{
			Interlocked.Add(ref _uploadBytes, count);
		}
		else
		{
			Interlocked.Add(ref _downloadBytes, count);
		}
		Render(force: false);
	}

	private static void Render(bool force)
	{
		if (ShowLog)
		{
			return;
		}
		long now = Environment.TickCount64;
		long last = Volatile.Read(ref _lastRenderTick);
		if (!force && now - last < RenderIntervalMs)
		{
			return;
		}
		if (!force && Interlocked.CompareExchange(ref _lastRenderTick, now, last) != last)
		{
			return;
		}
		if (force)
		{
			Volatile.Write(ref _lastRenderTick, now);
		}
		string text = $"即時流量 - 作用中連線: {_activeConnections}  上傳: {FormatBytes(_uploadBytes)}  下載: {FormatBytes(_downloadBytes)}";
		lock (Sync)
		{
			Console.Write("\r" + text.PadRight(80));
		}
	}

	private static string FormatBytes(long bytes)
	{
		double num = bytes;
		int num2 = 0;
		while (num >= 1024.0 && num2 < SizeUnits.Length - 1)
		{
			num /= 1024.0;
			num2++;
		}
		return $"{num:0.##} {SizeUnits[num2]}";
	}
}
