using System.Text.Json;

namespace Rotamo.AppHost.Tests.Realms;

/// <summary>Reads files of the repository that describe the same Keycloak clients.</summary>
public static class RepositoryFiles
{
    public static string ReadText(params string[] relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Rotamo.slnx")))
            directory = directory.Parent;

        var root = directory?.FullName ?? throw new InvalidOperationException("Rotamo.slnx was not found above the test output.");

        return File.ReadAllText(Path.Combine([root, .. relativePath]));
    }

    public static JsonElement ReadRealm()
    {
        using var document = JsonDocument.Parse(ReadText("infra", "keycloak", "realm-rotamo.json"));

        return document.RootElement.Clone();
    }
}
