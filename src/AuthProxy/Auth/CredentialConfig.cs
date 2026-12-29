internal sealed record CredentialConfig(
	string? Username = null,
	string? EncryptedPassword = null,
	string? Password = null);
