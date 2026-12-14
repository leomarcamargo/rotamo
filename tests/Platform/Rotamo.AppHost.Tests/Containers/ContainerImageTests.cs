using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Rotamo.AppHost.Profiles;
using Rotamo.Testing.Containers;
using Shouldly;

namespace Rotamo.AppHost.Tests.Containers;

public sealed class ContainerImageTests
{
    [Fact]
    public async Task Image_WhenRabbitMq_ShouldMatchTheAppHost() =>
        Normalize(RabbitMqContainers.Image).ShouldBe(await ReadImageAsync("rabbitmq"));

    [Fact]
    public async Task Image_WhenSqlServer_ShouldMatchTheAppHost() =>
        Normalize(SqlServerContainers.Image).ShouldBe(await ReadImageAsync("sql"));

    // Reads the image and tag from the model, which is only built, never started, so Docker is not needed.
    private static async Task<string> ReadImageAsync(string resourceName)
    {
        await using var builder = await DistributedApplicationTestingBuilder.CreateAsync(
            typeof(RunProfiles),
            TestContext.Current.CancellationToken);

        var resource = builder.Resources.Single(candidate => candidate.Name == resourceName);
        var imageAnnotation = resource.Annotations.OfType<ContainerImageAnnotation>().Single();

        return Normalize($"{imageAnnotation.Image}:{imageAnnotation.Tag}");
    }

    // The registry and the repository path differ in spelling (library/rabbitmq, mcr.microsoft.com/...): keep the last
    // segment of the name and the tag.
    private static string Normalize(string image)
    {
        var separator = image.LastIndexOf(':');
        var name = image[..separator];
        var tag = image[(separator + 1)..];

        return $"{name[(name.LastIndexOf('/') + 1)..]}:{tag}";
    }
}
