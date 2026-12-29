using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

internal static class CredentialProvider
{
	private static readonly string ConfigPath = Path.Combine(AppContext.BaseDirectory, "credentials.json");
	private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

	public static (string Username, string Password, bool FromUserInput) GetCredentials(bool forcePrompt = false)
	{
		string? username = forcePrompt ? null : Environment.GetEnvironmentVariable("AUTHPROXY_USERNAME");
		string? password = forcePrompt ? null : Environment.GetEnvironmentVariable("AUTHPROXY_PASSWORD");
		bool fromUserInput = false;

		if (!forcePrompt && (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password)))
		{
			LoadFromConfigFile(ref username, ref password);
		}

		if (string.IsNullOrEmpty(username))
		{
			Console.Write("請輸入代理帳號：");
			username = Console.ReadLine() ?? string.Empty;
			fromUserInput = true;
		}
		if (string.IsNullOrEmpty(password))
		{
			password = ReadSilentPassword("請輸入代理密碼（不顯示任何字元）：");
			fromUserInput = true;
		}

		return (username, password, fromUserInput);
	}

	public static string BuildBasicAuthHeader(string username, string password)
	{
		byte[] rawBytes = Encoding.UTF8.GetBytes($"{username}:{password}");
		try
		{
			return $"Basic {Convert.ToBase64String(rawBytes)}";
		}
		finally
		{
			CryptographicOperations.ZeroMemory(rawBytes);
		}
	}

	private static void LoadFromConfigFile(ref string? username, ref string? password)
	{
		if (!File.Exists(ConfigPath))
		{
			return;
		}

		try
		{
			using FileStream stream = File.OpenRead(ConfigPath);
			if (JsonSerializer.Deserialize<CredentialConfig>(stream) is not { } config)
			{
				return;
			}

			username = string.IsNullOrEmpty(username) ? config.Username : username;
			password = string.IsNullOrEmpty(password)
				? TryDecryptPassword(config.EncryptedPassword) ?? config.Password
				: password;
		}
		catch (Exception ex)
		{
			Console.WriteLine($"讀取設定檔失敗：{ex.Message}");
		}
	}

	private static string? TryDecryptPassword(string? encryptedBase64)
	{
		if (string.IsNullOrEmpty(encryptedBase64) || !OperatingSystem.IsWindows())
		{
			return null;
		}

		byte[] encryptedBytes = Convert.FromBase64String(encryptedBase64);
		byte[] plainBytes = ProtectedData.Unprotect(encryptedBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
		try
		{
			return Encoding.UTF8.GetString(plainBytes);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(plainBytes);
		}
	}

	public static void PromptSaveEncrypted(string username, string password)
	{
		if (!OperatingSystem.IsWindows() || username.Length == 0 || password.Length == 0)
		{
			return;
		}

		Console.Write("是否將帳號與加密密碼（Windows DPAPI）儲存至 credentials.json? (Y/N)：");
		if (!string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
		{
			return;
		}

		byte[] plainBytes = Encoding.UTF8.GetBytes(password);
		try
		{
			byte[] encryptedBytes = ProtectedData.Protect(plainBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
			CredentialConfig config = new(username, Convert.ToBase64String(encryptedBytes));
			File.WriteAllText(ConfigPath, JsonSerializer.Serialize(config, JsonOptions));
			Console.WriteLine("已將加密憑證儲存至 credentials.json（僅限目前 Windows 使用者帳號可解密）。");
		}
		catch (Exception ex)
		{
			Console.WriteLine($"儲存加密設定檔失敗：{ex.Message}");
		}
		finally
		{
			CryptographicOperations.ZeroMemory(plainBytes);
		}
	}

	private static string ReadSilentPassword(string prompt)
	{
		Console.Write(prompt);
		StringBuilder sb = new();
		while (true)
		{
			ConsoleKeyInfo key = Console.ReadKey(intercept: true);
			switch (key.Key)
			{
				case ConsoleKey.Enter:
					Console.WriteLine();
					return sb.ToString();
				case ConsoleKey.Backspace when sb.Length > 0:
					sb.Length--;
					break;
				default:
					if (!char.IsControl(key.KeyChar))
					{
						sb.Append(key.KeyChar);
					}
					break;
			}
		}
	}
}
