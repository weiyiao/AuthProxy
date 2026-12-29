using System;
using System.Threading.Tasks;

internal static class Program
{
	private const string ListenHost = "127.0.0.1";
	private const int ListenPort = 3128;
	private const string UpstreamHost = "192.168.1.2";
	private const int UpstreamPort = 80;

	private static async Task Main()
	{
		Console.WriteLine("==================================================================");
		Console.WriteLine(" Auth-Proxy");
		Console.WriteLine(" Developed by Coretronic Intelligent Cloud Service Corp. (CiCS)");
		Console.WriteLine("==================================================================");
		Console.WriteLine();

		var (username, password) = CredentialProvider.GetCredentials();
		string authHeader = CredentialProvider.BuildBasicAuthHeader(username, password);

		Console.Write("是否顯示詳細記錄(Log)? (Y/N)：");
		TrafficStats.ShowLog = string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase);

		ProxyServer server = new ProxyServer(ListenHost, ListenPort, UpstreamHost, UpstreamPort, authHeader);
		await server.RunAsync();
	}
}
