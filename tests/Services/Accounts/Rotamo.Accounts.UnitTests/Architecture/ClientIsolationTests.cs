using System.Reflection;
using Rotamo.Accounts.Application.Clients.Files;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Architecture;

public sealed class ClientIsolationTests
{
    private const string ClientsNamespace = "Rotamo.Accounts.Application.Clients";

    [Fact]
    public void Constructors_ShouldTakeClientInterfacesOnly()
    {
        var application = typeof(IFilesClient).Assembly;

        // A constructor parameter that is a client class would let a handler call HTTP directly.
        var offenders = application.GetTypes()
            .Where(type => !IsInClients(type))
            .SelectMany(type => type
                .GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .SelectMany(constructor => constructor.GetParameters())
                .Where(parameter => IsInClients(parameter.ParameterType) && !parameter.ParameterType.IsInterface)
                .Select(parameter => $"{type.FullName} takes {parameter.ParameterType.FullName}"))
            .ToList();

        offenders.ShouldBeEmpty();
    }

    private static bool IsInClients(Type type) =>
        type.Namespace?.StartsWith(ClientsNamespace, StringComparison.Ordinal) == true;
}
