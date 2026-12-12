using System.Text.RegularExpressions;
using Shouldly;

namespace Rotamo.AppHost.Tests.Realms;

/// <summary>
/// The Keycloak clients that have a secret are listed in the realm, the AppHost, the OpenBao seed, the development
/// parameters and the Compose example. A client missing from one of them only fails when the stack starts.
/// </summary>
public sealed class ClientListTests
{
    [Fact]
    public void ClientsWithASecret_ShouldBeTheSameInEveryFile()
    {
        var expected = ClientsInRealm();

        expected.ShouldNotBeEmpty();
        ClientsInAppHost().ShouldBe(expected, ignoreOrder: true);
        ClientsInSeed().ShouldBe(expected, ignoreOrder: true);
        ClientsInDevelopmentParameters().ShouldBe(expected, ignoreOrder: true);
        ClientsInComposeExample().ShouldBe(expected, ignoreOrder: true);
    }

    [Fact]
    public void ClientsWithAnAppRoleSecretId_ShouldBeTheClientsWithASecret()
    {
        var expected = ClientsInRealm();

        Matches(
            RepositoryFiles.ReadText("src", "Platform", "Rotamo.AppHost", "appsettings.Development.json"),
            "\"openbao-approle-([a-z]+)-secret-id\"",
            name => name).ShouldBe(expected, ignoreOrder: true);

        Matches(
            RepositoryFiles.ReadText("deploy", "compose", ".env.example"),
            "^OPENBAO_APPROLE_([A-Z]+)_SECRET_ID=",
            name => name.ToLowerInvariant(),
            RegexOptions.Multiline).ShouldBe(expected, ignoreOrder: true);
    }

    private static List<string> ClientsInRealm() => Matches(
        RepositoryFiles.ReadText("infra", "keycloak", "realm-rotamo.json"),
        @"\$\{KEYCLOAK_CLIENT_([A-Z]+)_SECRET\}",
        name => name.ToLowerInvariant());

    private static List<string> ClientsInAppHost()
    {
        var text = RepositoryFiles.ReadText("src", "Platform", "Rotamo.AppHost", "AppHost.cs");
        var list = Regex.Match(text, @"foreach \(var client in new\[\] \{([^}]*)\}\)").Groups[1].Value;

        return Matches(list, "\"([a-z]+)\"", name => name);
    }

    private static List<string> ClientsInSeed()
    {
        var text = RepositoryFiles.ReadText("infra", "openbao", "seed.sh");
        var list = Regex.Match(text, @"for client in ([a-z ]+); do").Groups[1].Value;

        return list.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    private static List<string> ClientsInDevelopmentParameters() => Matches(
        RepositoryFiles.ReadText("src", "Platform", "Rotamo.AppHost", "appsettings.Development.json"),
        "\"keycloak-client-([a-z]+)-secret\"",
        name => name);

    private static List<string> ClientsInComposeExample() => Matches(
        RepositoryFiles.ReadText("deploy", "compose", ".env.example"),
        "^KEYCLOAK_CLIENT_([A-Z]+)_SECRET=",
        name => name.ToLowerInvariant(),
        RegexOptions.Multiline);

    private static List<string> Matches(
        string text,
        string pattern,
        Func<string, string> normalize,
        RegexOptions options = RegexOptions.None) => Regex
        .Matches(text, pattern, options)
        .Select(match => normalize(match.Groups[1].Value))
        .Distinct()
        .ToList();
}
