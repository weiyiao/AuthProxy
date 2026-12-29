using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

internal static class CredentialProvider
{
	private static readonly string ConfigPath = Path.Combine(AppContext.BaseDirectory, "credentials.json");
	private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };

	public static (string Username, string Password) GetCredentials()
	{
		string? username = Environment.GetEnvironmentVariable("AUTHPROXY_USERNAME");
		string? password = Environment.GetEnvironmentVariable("AUTHPROXY_PASSWORD");
		bool promptSaveEncrypted = false;

		if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
		{
			LoadFromConfigFile(ref username, ref password);
		}

		if (string.IsNullOrEmpty(username))
		{
			Console.Write("請輸入代理帳號：");
			username = Console.ReadLine() ?? string.Empty;
			promptSaveEncrypted = true;
		}
		if (string.IsNullOrEmpty(password))
		{
			password = ReadSilentPassword("請輸入代理密碼（不顯示任何字元）：");
			promptSaveEncrypted = true;
		}

		if (promptSaveEncrypted && OperatingSystem.IsWindows() && !string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
		{
			TryAskSaveEncrypted(username, password);
		}

		return (username, password);
	}

	public static string BuildBasicAuthHeader(string username, string password)
	{
		byte[] rawBytes = Encoding.UTF8.GetBytes($"{username}:{password}");
		try
		{
			return "Basic " + Convert.ToBase64String(rawBytes);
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
			CredentialConfig? config = JsonSerializer.Deserialize<CredentialConfig>(stream);
			if (config == null)
			{
				return;
			}

			if (string.IsNullOrEmpty(username))
			{
				username = config.Username;
			}
			if (string.IsNullOrEmpty(password))
			{
				password = TryDecryptPassword(config.EncryptedPassword) ?? config.Password;
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("讀取設定檔失敗：" + ex.Message);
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

	private static void TryAskSaveEncrypted(string username, string password)
	{
		Console.Write("是否將帳號與加密密碼（Windows DPAPI）儲存至 credentials.json? (Y/N)：");
		if (!string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
		{
			return;
		}

		if (!OperatingSystem.IsWindows())
		{
			return;
		}

		byte[] plainBytes = Encoding.UTF8.GetBytes(password);
		try
		{
			byte[] encryptedBytes = ProtectedData.Protect(plainBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
			CredentialConfig config = new CredentialConfig
			{
				Username = username,
				EncryptedPassword = Convert.ToBase64String(encryptedBytes)
			};
			File.WriteAllText(ConfigPath, JsonSerializer.Serialize(config, JsonOptions));
			Console.WriteLine("已將加密憑證儲存至 credentials.json（僅限目前 Windows 使用者帳號可解密）。");
		}
		catch (Exception ex)
		{
			Console.WriteLine("儲存加密設定檔失敗：" + ex.Message);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(plainBytes);
		}
	}

	private static string ReadSilentPassword(string prompt)
	{
		Console.Write(prompt);
		StringBuilder sb = new StringBuilder();
		while (true)
		{
			ConsoleKeyInfo key = Console.ReadKey(intercept: true);
			if (key.Key == ConsoleKey.Enter)
			{
				break;
			}
			if (key.Key == ConsoleKey.Backspace)
			{
				if (sb.Length > 0)
				{
					sb.Length--;
				}
			}
			else if (!char.IsControl(key.KeyChar))
			{
				sb.Append(key.KeyChar);
			}
		}
		Console.WriteLine();
		return sb.ToString();
	}
}
