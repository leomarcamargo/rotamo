using Microsoft.Extensions.Configuration;
using Rotamo.Infrastructure.CrossCutting.Vault.Configurations;
using Rotamo.Infrastructure.CrossCutting.Vault.Options;
using Rotamo.Infrastructure.CrossCutting.Vault.Readers;

namespace Rotamo.Infrastructure.CrossCutting.Vault.Extensions;

/// <summary>Adds the vault as a configuration source.</summary>
public static class VaultConfigurationExtensions
{
    /// <summary>
    /// Adds secrets from OpenBao/Vault, using the settings in the <c>Vault</c> section of the configuration built so
    /// far. With <c>Vault:Enabled</c> false or missing, nothing is added and user secrets keep working.
    /// </summary>
    /// <param name="builder">The configuration builder, with the <c>Vault</c> section already added.</param>
    /// <param name="reloadFailed">Called when a periodic reload fails, for example to log it.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IConfigurationBuilder AddVault(
        this IConfigurationBuilder builder,
        Action<Exception>? reloadFailed = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var vaultOptions = ReadOptions(builder.Build().GetSection(VaultOptions.SectionName));
        if (!vaultOptions.Enabled)
            return builder;

        return builder.Add(new VaultConfigurationSource(vaultOptions, new VaultSharpSecretReader(vaultOptions)) { ReloadFailed = reloadFailed });
    }

    private static VaultOptions ReadOptions(IConfigurationSection section)
    {
        var vaultOptions = new VaultOptions
        {
            Enabled = bool.TryParse(section["Enabled"], out var enabled) && enabled,
            Address = section["Address"] ?? string.Empty,
            RoleId = section["RoleId"] ?? string.Empty,
            SecretId = section["SecretId"] ?? string.Empty,
        };

        if (!string.IsNullOrWhiteSpace(section["MountPoint"]))
            vaultOptions.MountPoint = section["MountPoint"]!;

        if (TimeSpan.TryParse(section["ReloadInterval"], System.Globalization.CultureInfo.InvariantCulture, out var interval))
            vaultOptions.ReloadInterval = interval;

        if (int.TryParse(section["StartupAttempts"], System.Globalization.CultureInfo.InvariantCulture, out var attempts) && attempts > 0)
            vaultOptions.StartupAttempts = attempts;

        if (TimeSpan.TryParse(section["StartupRetryDelay"], System.Globalization.CultureInfo.InvariantCulture, out var retryDelay))
            vaultOptions.StartupRetryDelay = retryDelay;

        foreach (var path in section.GetSection("Paths").GetChildren().Select(child => child.Value))
        {
            if (!string.IsNullOrWhiteSpace(path))
                vaultOptions.Paths.Add(path);
        }

        if (vaultOptions.Enabled && (vaultOptions.Address.Length == 0 || vaultOptions.RoleId.Length == 0 || vaultOptions.SecretId.Length == 0))
            throw new InvalidOperationException("Vault is enabled but Vault:Address, Vault:RoleId or Vault:SecretId is missing.");

        return vaultOptions;
    }
}
