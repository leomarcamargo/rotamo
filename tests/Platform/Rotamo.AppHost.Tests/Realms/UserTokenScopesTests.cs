using Shouldly;

namespace Rotamo.AppHost.Tests.Realms;

/// <summary>
/// A realm that lists its own client scopes does not get the built-in ones, so the subject and the realm roles of a
/// user token only exist if the realm file defines and assigns them. The APIs rely on both.
/// </summary>
public sealed class UserTokenScopesTests
{
    [Theory]
    [InlineData("basic", "oidc-sub-mapper")]
    [InlineData("roles", "oidc-usermodel-realm-role-mapper")]
    public void Realm_ShouldDefineTheScopeWithItsMapper(
        string scope,
        string mapper)
    {
        var realm = RepositoryFiles.ReadRealm();

        var mappers = realm.GetProperty("clientScopes").EnumerateArray()
            .Single(clientScope => clientScope.GetProperty("name").GetString() == scope)
            .GetProperty("protocolMappers").EnumerateArray()
            .Select(protocolMapper => protocolMapper.GetProperty("protocolMapper").GetString());

        mappers.ShouldContain(mapper);
    }

    [Theory]
    [InlineData("rotamo-backoffice")]
    [InlineData("rotamo-scalar")]
    public void UserClient_ShouldListOnlyScopesTheRealmDefines(string clientId)
    {
        var realm = RepositoryFiles.ReadRealm();
        var defined = realm.GetProperty("clientScopes").EnumerateArray()
            .Select(clientScope => clientScope.GetProperty("name").GetString())
            .ToList();

        var defaults = realm.GetProperty("clients").EnumerateArray()
            .Single(client => client.GetProperty("clientId").GetString() == clientId)
            .GetProperty("defaultClientScopes").EnumerateArray()
            .Select(clientScope => clientScope.GetString());

        // A scope that is listed but not defined is ignored by Keycloak, and its claims silently never reach the token.
        defaults.ShouldBeSubsetOf(defined);
    }

    [Theory]
    [InlineData("rotamo-backoffice")]
    [InlineData("rotamo-scalar")]
    public void UserClient_ShouldReceiveTheSubjectAndTheRealmRoles(string clientId)
    {
        var realm = RepositoryFiles.ReadRealm();

        var defaults = realm.GetProperty("clients").EnumerateArray()
            .Single(client => client.GetProperty("clientId").GetString() == clientId)
            .GetProperty("defaultClientScopes").EnumerateArray()
            .Select(clientScope => clientScope.GetString());

        defaults.ShouldContain("basic");
        defaults.ShouldContain("roles");
    }
}
