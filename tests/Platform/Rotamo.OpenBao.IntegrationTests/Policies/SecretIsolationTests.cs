using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rotamo.OpenBao.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.OpenBao.IntegrationTests.Policies;

// Checks that the AppRole of each service reads only its own secrets. Requires Docker.
[Collection(OpenBaoDefinition.Name)]
public sealed class SecretIsolationTests(OpenBaoFixture openBaoFixture)
{
    public static TheoryData<string> Services => new(OpenBaoFixture.Services);

    [Theory]
    [MemberData(nameof(Services))]
    public async Task ReadSecret_WhenTheSecretIsOfTheSameService_ShouldReturnItsKeycloakClientSecret(string service)
    {
        var token = await openBaoFixture.GetTokenAsync(service);

        using var response = await openBaoFixture.ReadSecretAsync(token, $"rotamo/{service}/keycloak");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var data = body.GetProperty("data").GetProperty("data");
        data.GetProperty("Keycloak:ClientId").GetString().ShouldBe($"rotamo-{service}");
        data.GetProperty("Keycloak:ClientSecret").GetString().ShouldBe(OpenBaoFixture.ClientSecretOf(service));
    }

    [Fact]
    public async Task ReadSecret_WhenRidesReadsPayments_ShouldBeDenied()
    {
        var token = await openBaoFixture.GetTokenAsync("rides");

        using var response = await openBaoFixture.ReadSecretAsync(token, "rotamo/payments/keycloak");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [MemberData(nameof(Services))]
    public async Task ReadSecret_WhenTheSecretIsOfAnotherService_ShouldBeDenied(string service)
    {
        var token = await openBaoFixture.GetTokenAsync(service);

        foreach (var other in OpenBaoFixture.Services.Where(candidate => candidate != service))
        {
            using var response = await openBaoFixture.ReadSecretAsync(token, $"rotamo/{other}/keycloak");

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden, $"{service} must not read the secrets of {other}");
        }
    }

    [Fact]
    public async Task ReadSecret_WhenTheSecretIsTheSample_ShouldBeDeniedToAService()
    {
        var token = await openBaoFixture.GetTokenAsync("rides");

        using var response = await openBaoFixture.ReadSecretAsync(token, "rotamo/sample/example");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Login_WhenTheSecretIdBelongsToAnotherService_ShouldFail()
    {
        using var response = await openBaoFixture.LoginAsync("rides", OpenBaoFixture.SecretIdOf("fleet"));

        response.IsSuccessStatusCode.ShouldBeFalse();
    }

    [Fact]
    public async Task Login_WhenTheSecretIdIsUnknown_ShouldFail()
    {
        using var response = await openBaoFixture.LoginAsync("rides", "wrong-secret-id");

        response.IsSuccessStatusCode.ShouldBeFalse();
    }
}
