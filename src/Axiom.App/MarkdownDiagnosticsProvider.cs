using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

internal static class MarkdownDiagnosticsProvider
{
    internal static string Create(AppDataPaths paths
                                , Assembly      applicationAssembly
                                , string        applicationDirectory)
    {
        var identity = ApplicationBuildIdentity.FromAssembly(applicationAssembly);
        var lines = new[]
        {
            "Application: Axiom Markdown"
          , "Version: " + identity.InformationalVersion
          , "Operating system: " + RuntimeInformation.OSDescription
          , ".NET runtime: " + RuntimeInformation.FrameworkDescription
          , "Process architecture: " + RuntimeInformation.ProcessArchitecture
          , "Application directory: " + applicationDirectory
          , "Local state root: " + paths.Root
          , "Database: " + DatabaseSummary(paths.DatabasePath)
          , "Logs: " + LogSummary(paths.LogDirectory)
        };

        return string.Join(Environment.NewLine, lines);
    }

    private static string DatabaseSummary(string path)
    {
        try
        {
            var database = new FileInfo(path);
            return database.Exists ? $"present ({database.Length.ToString("N0", CultureInfo.InvariantCulture)} bytes)" : "not present";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return "metadata unavailable";
        }
    }

    private static string LogSummary(string directory)
    {
        if (!Directory.Exists(directory)) return "directory not created";

        try
        {
            var logTimes = Directory.EnumerateFiles(directory, "axiom-*.log", SearchOption.TopDirectoryOnly)
                                    .Select(File.GetLastWriteTimeUtc)
                                    .OrderDescending()
                                    .ToArray();
            if (logTimes.Length == 0) return "0 log files";

            var newestLog = logTimes[0].ToString("O", CultureInfo.InvariantCulture);
            return $"{logTimes.Length.ToString("N0", CultureInfo.InvariantCulture)} log files; newest modified {newestLog}";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return "directory exists; log metadata unavailable";
        }
    }
}
