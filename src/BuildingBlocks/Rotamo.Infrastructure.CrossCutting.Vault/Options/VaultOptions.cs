namespace Rotamo.Infrastructure.CrossCutting.Vault.Options;

/// <summary>Settings read from the <c>Vault</c> configuration section.</summary>
public sealed class VaultOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Vault";

    /// <summary>Gets or sets whether the Vault provider is active. When <see langword="false"/>, configuration comes from the other sources (user secrets locally).</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets the OpenBao or Vault address, for example <c>http://localhost:8200</c>.</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>Gets or sets the AppRole role id of the service.</summary>
    public string RoleId { get; set; } = string.Empty;

    /// <summary>Gets or sets the AppRole secret id of the service (the only secret delivered outside the vault).</summary>
    public string SecretId { get; set; } = string.Empty;

    /// <summary>Gets or sets the KV v2 mount point.</summary>
    public string MountPoint { get; set; } = "secret";

    /// <summary>Gets or sets the secret paths to load, for example <c>rotamo/rides</c>. Each key in a secret is a configuration key (use <c>:</c> for nesting).</summary>
    public IList<string> Paths { get; } = [];

    /// <summary>Gets or sets how many times the first load is tried before the start fails. The vault may still be seeding when a service starts.</summary>
    public int StartupAttempts { get; set; } = 30;

    /// <summary>Gets or sets the wait between two attempts of the first load.</summary>
    public TimeSpan StartupRetryDelay { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>Gets or sets how often the secrets are read again. <see cref="TimeSpan.Zero"/> disables the reload.</summary>
    public TimeSpan ReloadInterval { get; set; } = TimeSpan.FromMinutes(5);
}
