using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace Rotamo.BuildingBlocks.Tests.Fakes;

/// <summary>A host environment with the name a test needs.</summary>
/// <param name="environmentName">The environment name, for example <c>Production</c>.</param>
public sealed class FakeHostEnvironment(string environmentName) : IHostEnvironment
{
    public string EnvironmentName { get; set; } = environmentName;

    public string ApplicationName { get; set; } = "Tests";

    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
