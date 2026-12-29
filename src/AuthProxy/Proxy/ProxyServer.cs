using System.Net;
using System.Net.Sockets;
using System.Text;

internal enum ProxyAuthCheckStatus
{
	Valid,
	InvalidCredentials,
	Unreachable,
	OtherError
}

internal sealed class ProxyServer(
	string listenHost,
	int listenPort,
	string upstreamHost,
	int upstreamPort,
	string authHeaderValue)
{
	private const string VerifyProbeTarget = "www.google.com:443";
	private long _connectionCounter;

	public static async Task<(ProxyAuthCheckStatus Status, string Detail)> VerifyUpstreamAuthAsync(
		string upstreamHost,
		int upstreamPort,
		string authHeaderValue,
		int timeoutSeconds = 5)
	{
		using CancellationTokenSource cts = new(TimeSpan.FromSeconds(timeoutSeconds));
		try
		{
			using TcpClient upstream = new();
			await upstream.ConnectAsync(upstreamHost, upstreamPort, cts.Token);
			using NetworkStream stream = upstream.GetStream();

			string probe = $"CONNECT {VerifyProbeTarget} HTTP/1.1\r\nHost: {VerifyProbeTarget}\r\nProxy-Authorization: {authHeaderValue}\r\nProxy-Connection: Close\r\n\r\n";
			await stream.WriteAsync(Encoding.ASCII.GetBytes(probe), cts.Token);

			byte[]? rawResponse = await HttpHelper.ReadHeaderBytesAsync(stream).WaitAsync(cts.Token);
			if (rawResponse is null)
			{
				return (ProxyAuthCheckStatus.Unreachable, "上游代理未回傳任何回應。");
			}

			string statusLine = Encoding.ASCII.GetString(rawResponse).Split("\r\n", 2)[0];
			return statusLine.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries) switch
			{
				[var proto, "200", ..] when proto.StartsWith("HTTP/", StringComparison.OrdinalIgnoreCase)
					=> (ProxyAuthCheckStatus.Valid, statusLine),
				[var proto, "407", ..] when proto.StartsWith("HTTP/", StringComparison.OrdinalIgnoreCase)
					=> (ProxyAuthCheckStatus.InvalidCredentials, statusLine),
				_ => (ProxyAuthCheckStatus.OtherError, statusLine)
			};
		}
		catch (OperationCanceledException)
		{
			return (ProxyAuthCheckStatus.Unreachable, $"連線逾時（超過 {timeoutSeconds} 秒）。");
		}
		catch (Exception ex)
		{
			return (ProxyAuthCheckStatus.Unreachable, ex.Message);
		}
	}

	public async Task RunAsync()
	{
		TcpListener listener = new(IPAddress.Parse(listenHost), listenPort);
		listener.Start();
		Console.WriteLine($"Auth-Proxy 已啟動，監聽 http://{listenHost}:{listenPort}");
		Console.WriteLine($"上游代理：{upstreamHost}:{upstreamPort}");

		while (true)
		{
			TcpClient client = await listener.AcceptTcpClientAsync();
			_ = HandleClientAsync(client, Interlocked.Increment(ref _connectionCounter));
		}
	}

	private async Task HandleClientAsync(TcpClient client, long connectionId)
	{
		LogTraffic($"#{connectionId} 連線建立 <- {client.Client.RemoteEndPoint?.ToString() ?? "未知"}");
		TrafficStats.ConnectionOpened();

		try
		{
			using (client)
			using (NetworkStream clientStream = client.GetStream())
			{
				while (await HttpHelper.ReadHeaderBytesAsync(clientStream) is { } rawHeaders)
				{
					string[] lines = Encoding.ASCII.GetString(rawHeaders).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
					if (lines.Length == 0)
					{
						break;
					}

					var (method, target, version) = HttpHelper.ParseRequestLine(lines[0]);
					var headers = HttpHelper.ParseHeaderLines(lines.Skip(1));

					if (string.Equals(method, "CONNECT", StringComparison.OrdinalIgnoreCase))
					{
						LogTraffic($"#{connectionId} CONNECT {target}");
						await HandleConnectAsync(client, clientStream, target, version, headers, connectionId);
						break;
					}

					LogTraffic($"#{connectionId} {method} {target}");
					if (!await HandlePlainHttpAsync(clientStream, method, target, version, headers, connectionId))
					{
						break;
					}
				}
			}
		}
		catch (Exception ex)
		{
			LogTraffic($"#{connectionId} 連線發生錯誤：{ex.Message}");
		}
		finally
		{
			LogTraffic($"#{connectionId} 連線結束");
			TrafficStats.ConnectionClosed();
		}
	}

	private async Task HandleConnectAsync(
		TcpClient client,
		NetworkStream clientStream,
		string target,
		string version,
		List<(string Name, string Value)> headers,
		long connectionId)
	{
		using TcpClient upstream = new();
		await upstream.ConnectAsync(upstreamHost, upstreamPort);
		using NetworkStream upstreamStream = upstream.GetStream();

		StringBuilder sb = new();
		sb.Append($"CONNECT {target} {version}\r\nHost: {target}\r\n");
		HttpHelper.AppendPassthroughHeaders(sb, headers);
		sb.Append($"Proxy-Authorization: {authHeaderValue}\r\nProxy-Connection: Keep-Alive\r\n\r\n");
		await upstreamStream.WriteAsync(Encoding.ASCII.GetBytes(sb.ToString()));

		if (await HttpHelper.ReadHeaderBytesAsync(upstreamStream) is not { } responseHeaders)
		{
			return;
		}

		await clientStream.WriteAsync(responseHeaders);
		string statusLine = Encoding.ASCII.GetString(responseHeaders).Split("\r\n", 2)[0];
		if (!HttpHelper.IsSuccessStatusLine(statusLine))
		{
			LogTraffic($"#{connectionId} CONNECT {target} 被上游拒絕：{statusLine}");
			return;
		}

		LogTraffic($"#{connectionId} 通道建立 {target}");
		ByteCounter upload = new();
		ByteCounter download = new();

		await Task.WhenAll(
			StreamCopier.CopyWithProgressAsync(clientStream, upstreamStream, upload, connectionId, target, isUpload: true, upstream.Client, LogTraffic),
			StreamCopier.CopyWithProgressAsync(upstreamStream, clientStream, download, connectionId, target, isUpload: false, client.Client, LogTraffic));

		LogTraffic($"#{connectionId} 通道關閉 {target}（上傳 {upload.Total} bytes，下載 {download.Total} bytes）");
	}

	private async Task<bool> HandlePlainHttpAsync(
		NetworkStream clientStream,
		string method,
		string target,
		string version,
		List<(string Name, string Value)> headers,
		long connectionId)
	{
		using TcpClient upstream = new();
		await upstream.ConnectAsync(upstreamHost, upstreamPort);
		using NetworkStream upstreamStream = upstream.GetStream();

		StringBuilder sb = new();
		sb.Append($"{method} {target} {version}\r\n");
		HttpHelper.AppendPassthroughHeaders(sb, headers);
		sb.Append($"Proxy-Authorization: {authHeaderValue}\r\n\r\n");
		await upstreamStream.WriteAsync(Encoding.ASCII.GetBytes(sb.ToString()));

		await ForwardBodyAsync(clientStream, upstreamStream, headers, isUpload: true);

		if (await HttpHelper.ReadHeaderBytesAsync(upstreamStream) is not { } rawResponseHeaders)
		{
			LogTraffic($"#{connectionId} {method} {target} 上游無回應");
			return false;
		}

		await clientStream.WriteAsync(rawResponseHeaders);
		string[] respLines = Encoding.ASCII.GetString(rawResponseHeaders).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
		var respHeaders = HttpHelper.ParseHeaderLines(respLines.Skip(1));
		LogTraffic($"#{connectionId} {method} {target} -> {respLines.ElementAtOrDefault(0)}");

		if (!await ForwardBodyAsync(upstreamStream, clientStream, respHeaders, isUpload: false))
		{
			await StreamCopier.CopyToEndAsync(upstreamStream, clientStream, isUpload: false);
			return false;
		}

		string? clientConn = HttpHelper.GetHeader(headers, "Connection");
		string? serverConn = HttpHelper.GetHeader(respHeaders, "Connection");
		bool clientClose = string.Equals(clientConn, "close", StringComparison.OrdinalIgnoreCase) ||
			(string.Equals(version, "HTTP/1.0", StringComparison.OrdinalIgnoreCase) &&
			 !string.Equals(clientConn, "keep-alive", StringComparison.OrdinalIgnoreCase));

		return !clientClose && !string.Equals(serverConn, "close", StringComparison.OrdinalIgnoreCase);
	}

	private static async Task<bool> ForwardBodyAsync(Stream source, Stream destination, List<(string Name, string Value)> headers, bool isUpload)
	{
		if (HttpHelper.GetHeader(headers, "Transfer-Encoding")?.Contains("chunked", StringComparison.OrdinalIgnoreCase) == true)
		{
			await StreamCopier.CopyChunkedBodyAsync(source, destination, isUpload);
			return true;
		}
		if (long.TryParse(HttpHelper.GetHeader(headers, "Content-Length"), out long length) && length > 0)
		{
			await StreamCopier.CopyExactAsync(source, destination, length, isUpload);
			return true;
		}
		return false;
	}

	private static void LogTraffic(string message)
	{
		if (TrafficStats.ShowLog)
		{
			Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
		}
	}
}
