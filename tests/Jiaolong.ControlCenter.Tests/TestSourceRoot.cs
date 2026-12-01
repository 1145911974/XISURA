using System.Reflection;

namespace Jiaolong.ControlCenter.Tests;

internal static class TestSourceRoot
{
    public static string Path => Resolve(Environment.GetEnvironmentVariable("XISURA_TEST_SOURCE_ROOT"));

    internal static string Resolve(string? explicitRoot)
    {
        string? root = explicitRoot ?? typeof(TestSourceRoot).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .SingleOrDefault(item => item.Key == "XisuraTestSourceRoot")?.Value;
        if (string.IsNullOrWhiteSpace(root) || !System.IO.Path.IsPathFullyQualified(root) ||
            !File.Exists(System.IO.Path.Combine(root, "Jiaolong.ControlCenter.slnx")) ||
            !Directory.Exists(System.IO.Path.Combine(root, "src", "Jiaolong.ControlCenter")))
            throw new DirectoryNotFoundException($"Test source root unavailable: '{root}'. Set XISURA_TEST_SOURCE_ROOT to the intended checkout.");
        return System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(root));
    }
}
