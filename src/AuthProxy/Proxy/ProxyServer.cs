using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

internal sealed class ProxyServer
{
	private readonly string _listenHost;
	private readonly int _listenPort;
	private readonly string _upstreamHost;
	private readonly int _upstreamPort;
	private readonly string _authHeaderValue;
	private long _connectionCounter;

	public ProxyServer(string listenHost, int listenPort, string upstreamHost, int upstreamPort, string authHeaderValue)
	{
		_listenHost = listenHost;
		_listenPort = listenPort;
		_upstreamHost = upstreamHost;
		_upstreamPort = upstreamPort;
		_authHeaderValue = authHeaderValue;
	}

	public async Task RunAsync()
	{
		TcpListener listener = new TcpListener(IPAddress.Parse(_listenHost), _listenPort);
		listener.Start();
		Console.WriteLine($"Auth-Proxy 已啟動，監聽 http://{_listenHost}:{_listenPort}");
		Console.WriteLine($"上游代理：{_upstreamHost}:{_upstreamPort}");

		while (true)
		{
			TcpClient client = await listener.AcceptTcpClientAsync();
			long connectionId = Interlocked.Increment(ref _connectionCounter);
			_ = HandleClientAsync(client, connectionId);
		}
	}

	private async Task HandleClientAsync(TcpClient client, long connectionId)
	{
		string remote = client.Client.RemoteEndPoint?.ToString() ?? "未知";
		LogTraffic($"#{connectionId} 連線建立 <- {remote}");
		TrafficStats.ConnectionOpened();

		try
		{
			using (client)
			using (NetworkStream clientStream = client.GetStream())
			{
				while (true)
				{
					byte[]? rawHeaders = await HttpHelper.ReadHeaderBytesAsync(clientStream);
					if (rawHeaders == null)
					{
						break;
					}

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
		using TcpClient upstream = new TcpClient();
		await upstream.ConnectAsync(_upstreamHost, _upstreamPort);
		using NetworkStream upstreamStream = upstream.GetStream();

		StringBuilder sb = new StringBuilder();
		sb.Append("CONNECT ").Append(target).Append(' ').Append(version).Append("\r\n");
		sb.Append("Host: ").Append(target).Append("\r\n");
		HttpHelper.AppendPassthroughHeaders(sb, headers);
		sb.Append("Proxy-Authorization: ").Append(_authHeaderValue).Append("\r\n");
		sb.Append("Proxy-Connection: Keep-Alive\r\n\r\n");

		await upstreamStream.WriteAsync(Encoding.ASCII.GetBytes(sb.ToString()));

		byte[]? responseHeaders = await HttpHelper.ReadHeaderBytesAsync(upstreamStream);
		if (responseHeaders == null)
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
		ByteCounter upload = new ByteCounter();
		ByteCounter download = new ByteCounter();

		Task upTask = StreamCopier.CopyWithProgressAsync(clientStream, upstreamStream, upload, connectionId, target, isUpload: true, upstream.Client, LogTraffic);
		Task downTask = StreamCopier.CopyWithProgressAsync(upstreamStream, clientStream, download, connectionId, target, isUpload: false, client.Client, LogTraffic);
		await Task.WhenAll(upTask, downTask);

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
		using TcpClient upstream = new TcpClient();
		await upstream.ConnectAsync(_upstreamHost, _upstreamPort);
		using NetworkStream upstreamStream = upstream.GetStream();

		StringBuilder sb = new StringBuilder();
		sb.Append(method).Append(' ').Append(target).Append(' ').Append(version).Append("\r\n");
		HttpHelper.AppendPassthroughHeaders(sb, headers);
		sb.Append("Proxy-Authorization: ").Append(_authHeaderValue).Append("\r\n\r\n");

		await upstreamStream.WriteAsync(Encoding.ASCII.GetBytes(sb.ToString()));

		string? reqTransferEncoding = HttpHelper.GetHeader(headers, "Transfer-Encoding");
		string? reqContentLength = HttpHelper.GetHeader(headers, "Content-Length");
		if (reqTransferEncoding?.Contains("chunked", StringComparison.OrdinalIgnoreCase) == true)
		{
			await StreamCopier.CopyChunkedBodyAsync(clientStream, upstreamStream, isUpload: true);
		}
		else if (long.TryParse(reqContentLength, out long reqLen) && reqLen > 0)
		{
			await StreamCopier.CopyExactAsync(clientStream, upstreamStream, reqLen, isUpload: true);
		}

		byte[]? rawResponseHeaders = await HttpHelper.ReadHeaderBytesAsync(upstreamStream);
		if (rawResponseHeaders == null)
		{
			LogTraffic($"#{connectionId} {method} {target} 上游無回應");
			return false;
		}

		await clientStream.WriteAsync(rawResponseHeaders);
		string[] respLines = Encoding.ASCII.GetString(rawResponseHeaders).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
		var respHeaders = HttpHelper.ParseHeaderLines(respLines.Skip(1));
		string statusLine = respLines.Length > 0 ? respLines[0] : string.Empty;
		LogTraffic($"#{connectionId} {method} {target} -> {statusLine}");

		string? respTransferEncoding = HttpHelper.GetHeader(respHeaders, "Transfer-Encoding");
		string? respContentLength = HttpHelper.GetHeader(respHeaders, "Content-Length");
		if (respTransferEncoding?.Contains("chunked", StringComparison.OrdinalIgnoreCase) == true)
		{
			await StreamCopier.CopyChunkedBodyAsync(upstreamStream, clientStream, isUpload: false);
		}
		else if (long.TryParse(respContentLength, out long respLen) && respLen > 0)
		{
			await StreamCopier.CopyExactAsync(upstreamStream, clientStream, respLen, isUpload: false);
		}
		else
		{
			await StreamCopier.CopyToEndAsync(upstreamStream, clientStream, isUpload: false);
			return false;
		}

		string? clientConn = HttpHelper.GetHeader(headers, "Connection");
		string? serverConn = HttpHelper.GetHeader(respHeaders, "Connection");
		bool clientClose = string.Equals(clientConn, "close", StringComparison.OrdinalIgnoreCase) ||
			(string.Equals(version, "HTTP/1.0", StringComparison.OrdinalIgnoreCase) &&
			 !string.Equals(clientConn, "keep-alive", StringComparison.OrdinalIgnoreCase));
		bool serverClose = string.Equals(serverConn, "close", StringComparison.OrdinalIgnoreCase);

		return !clientClose && !serverClose;
	}

	private static void LogTraffic(string message)
	{
		if (TrafficStats.ShowLog)
		{
			Console.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {message}");
		}
	}
}
