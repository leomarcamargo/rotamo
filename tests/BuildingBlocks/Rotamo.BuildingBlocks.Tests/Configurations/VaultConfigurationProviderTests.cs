using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using Rotamo.BuildingBlocks.Tests.Fakes;
using Rotamo.Infrastructure.CrossCutting.Vault.Configurations;
using Rotamo.Infrastructure.CrossCutting.Vault.Extensions;
using Rotamo.Infrastructure.CrossCutting.Vault.Options;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Configurations;

public sealed class VaultConfigurationProviderTests
{
    [Fact]
    public void Load_ShouldReadEveryConfiguredPathKeepingTheKeys()
    {
        var fakeReader = new FakeReader();
        fakeReader.Set("rotamo/rides", ("ConnectionStrings:Rides", "Server=x"), ("Jwt:Key", "k1"));
        fakeReader.Set("rotamo/shared", ("Redis:Password", "p"));

        using var vaultConfigurationProvider = CreateProvider(fakeReader, TimeSpan.Zero, "rotamo/rides", "rotamo/shared");
        vaultConfigurationProvider.Load();

        vaultConfigurationProvider.TryGet("ConnectionStrings:Rides", out var connection).ShouldBeTrue();
        connection.ShouldBe("Server=x");
        vaultConfigurationProvider.TryGet("Redis:Password", out var password).ShouldBeTrue();
        password.ShouldBe("p");
    }

    [Fact]
    public void Load_WhenTheVaultCannotBeRead_ShouldFail()
    {
        var fakeReader = new FakeReader { Failure = new InvalidOperationException("down") };

        using var vaultConfigurationProvider = CreateProvider(fakeReader, TimeSpan.Zero, "rotamo/rides");

        Should.Throw<InvalidOperationException>(vaultConfigurationProvider.Load);
    }

    [Fact]
    public void Load_WhenTheVaultIsNotReadyAtFirst_ShouldRetryAndLoad()
    {
        var fakeReader = new FakeReader { FailuresBeforeSuccess = 3 };
        fakeReader.Set("rotamo/rides", ("Jwt:Key", "k1"));

        using var vaultConfigurationProvider = CreateProvider(fakeReader, TimeSpan.Zero, "rotamo/rides");
        vaultConfigurationProvider.Load();

        vaultConfigurationProvider.TryGet("Jwt:Key", out var value).ShouldBeTrue();
        value.ShouldBe("k1");
    }

    [Fact]
    public void Load_WhenTheVaultStaysUnavailableForEveryAttempt_ShouldFail()
    {
        var fakeReader = new FakeReader { FailuresBeforeSuccess = 5 };
        fakeReader.Set("rotamo/rides", ("Jwt:Key", "k1"));

        using var vaultConfigurationProvider = CreateProvider(fakeReader, TimeSpan.Zero, "rotamo/rides");

        Should.Throw<InvalidOperationException>(vaultConfigurationProvider.Load);
    }

    [Fact]
    public async Task Load_WhenASecretChangesLater_ShouldReloadItAndSignalTheChange()
    {
        var fakeReader = new FakeReader();
        fakeReader.Set("rotamo/rides", ("Jwt:Key", "old"));
        using var vaultConfigurationProvider = CreateProvider(fakeReader, TimeSpan.FromMilliseconds(20), "rotamo/rides");
        var changed = new TaskCompletionSource();
        ChangeToken.OnChange(vaultConfigurationProvider.GetReloadToken, () => changed.TrySetResult());
        vaultConfigurationProvider.Load();

        fakeReader.Set("rotamo/rides", ("Jwt:Key", "new"));
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        vaultConfigurationProvider.TryGet("Jwt:Key", out var value).ShouldBeTrue();
        value.ShouldBe("new");
    }

    [Fact]
    public async Task Load_WhenALaterReloadFails_ShouldKeepThePreviousValuesAndReportTheError()
    {
        var fakeReader = new FakeReader();
        fakeReader.Set("rotamo/rides", ("Jwt:Key", "kept"));
        var reported = new TaskCompletionSource<Exception>();
        using var vaultConfigurationProvider = new VaultConfigurationProvider(
            Options(TimeSpan.FromMilliseconds(20), "rotamo/rides"), fakeReader, exception => reported.TrySetResult(exception));
        vaultConfigurationProvider.Load();

        fakeReader.Failure = new InvalidOperationException("down");
        var error = await reported.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        error.Message.ShouldBe("down");
        vaultConfigurationProvider.TryGet("Jwt:Key", out var value).ShouldBeTrue();
        value.ShouldBe("kept");
    }

    [Fact]
    public void AddVault_WhenDisabled_ShouldAddNothing()
    {
        var builder = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Vault:Enabled"] = "false", ["Local:Key"] = "from-user-secrets" });

        var sourcesBefore = builder.Sources.Count;
        builder.AddVault();

        builder.Sources.Count.ShouldBe(sourcesBefore);
        builder.Build()["Local:Key"].ShouldBe("from-user-secrets");
    }

    [Fact]
    public void AddVault_WhenEnabledWithoutCredentials_ShouldThrow()
    {
        var builder = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Vault:Enabled"] = "true" });

        Should.Throw<InvalidOperationException>(() => builder.AddVault());
    }

    private static VaultOptions Options(
        TimeSpan reload,
        params string[] paths)
    {
        var vaultOptions = new VaultOptions
        {
            Enabled = true,
            ReloadInterval = reload,
            StartupAttempts = 4,
            StartupRetryDelay = TimeSpan.Zero
        };
        foreach (var path in paths)
        {
            vaultOptions.Paths.Add(path);
        }

        return vaultOptions;
    }

    private static VaultConfigurationProvider CreateProvider(
        FakeReader fakeReader,
        TimeSpan reload,
        params string[] paths) =>
        new(Options(reload, paths), fakeReader);
}
