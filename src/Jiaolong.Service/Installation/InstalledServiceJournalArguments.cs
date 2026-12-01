using System.Text.RegularExpressions;
using Jiaolong.Service.Hosting;

namespace Jiaolong.Service.Installation;

internal static class InstalledServiceJournalArguments
{
    internal static string? Parse(string commandLine, string expectedExecutable)
    {
        var match = Regex.Match(commandLine,
            "\\A\"(?<exe>[^\"%\\r\\n]+)\"(?:[ \\t]+--control-journal-root[ \\t]+(?:\"(?<root>[^\"%\\r\\n]+)\"|(?<root>[^\\s\"%]+)))?[ \\t]*\\z",
            RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        if (!match.Success || match.Groups["root"].Value.EndsWith('\\') || !Path.IsPathFullyQualified(expectedExecutable) ||
            !string.Equals(match.Groups["exe"].Value, expectedExecutable, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Unrecognized installed service command line.");
        return match.Groups["root"].Success
            ? CandidateJournalRoot.Parse(["--control-journal-root", match.Groups["root"].Value])
            : null;
    }
}
