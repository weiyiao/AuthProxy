internal static class TrafficStats
{
	private const long RenderIntervalMs = 150;
	private static readonly Lock Sync = new();
	private static readonly string[] SizeUnits = ["B", "KB", "MB", "GB", "TB"];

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
		Interlocked.Add(ref isUpload ? ref _uploadBytes : ref _downloadBytes, count);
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
		if (!force && (now - last < RenderIntervalMs || Interlocked.CompareExchange(ref _lastRenderTick, now, last) != last))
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
			Console.Write($"\r{text.PadRight(80)}");
		}
	}

	private static string FormatBytes(long bytes)
	{
		double value = bytes;
		int unit = 0;
		while (value >= 1024.0 && unit < SizeUnits.Length - 1)
		{
			value /= 1024.0;
			unit++;
		}
		return $"{value:0.##} {SizeUnits[unit]}";
	}
}
