const string ListenHost = "127.0.0.1";
const int ListenPort = 3128;
const string UpstreamHost = "192.168.1.2";
const int UpstreamPort = 80;

Console.WriteLine("""
	==================================================================
	 Auth-Proxy
	 Developed by Coretronic Intelligent Cloud Service Corp. (CiCS)
	==================================================================
	""");
Console.WriteLine();

string authHeader;
bool forcePrompt = false;

while (true)
{
	var (username, password, fromUserInput) = CredentialProvider.GetCredentials(forcePrompt);
	authHeader = CredentialProvider.BuildBasicAuthHeader(username, password);

	Console.Write($"正在驗證上游代理 {UpstreamHost}:{UpstreamPort} ... ");
	var (status, detail) = await ProxyServer.VerifyUpstreamAuthAsync(UpstreamHost, UpstreamPort, authHeader);

	if (status == ProxyAuthCheckStatus.Valid)
	{
		Console.WriteLine("驗證成功！");
		if (fromUserInput)
		{
			CredentialProvider.PromptSaveEncrypted(username, password);
		}
		break;
	}

	if (status == ProxyAuthCheckStatus.InvalidCredentials)
	{
		Console.WriteLine($"驗證失敗（帳號或密碼無效：{detail}）");
		Console.Write("是否重新輸入帳號密碼? (Y/N)：");
		if (string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
		{
			forcePrompt = true;
			continue;
		}
		return;
	}

	string label = status == ProxyAuthCheckStatus.Unreachable ? "無法連線上游代理" : "上游回應非 200";
	Console.WriteLine($"{label}（{detail}）");
	Console.Write("是否仍要繼續啟動? (Y/N)：");
	if (string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
	{
		if (fromUserInput)
		{
			CredentialProvider.PromptSaveEncrypted(username, password);
		}
		break;
	}
	return;
}

Console.Write("是否顯示詳細記錄(Log)? (Y/N)：");
TrafficStats.ShowLog = string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase);

await new ProxyServer(ListenHost, ListenPort, UpstreamHost, UpstreamPort, authHeader).RunAsync();
