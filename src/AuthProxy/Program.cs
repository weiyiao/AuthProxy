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

var (username, password) = CredentialProvider.GetCredentials();
string authHeader = CredentialProvider.BuildBasicAuthHeader(username, password);

Console.Write("是否顯示詳細記錄(Log)? (Y/N)：");
TrafficStats.ShowLog = string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase);

await new ProxyServer(ListenHost, ListenPort, UpstreamHost, UpstreamPort, authHeader).RunAsync();
