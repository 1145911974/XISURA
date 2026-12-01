using Jiaolong.Service.Installation;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class InstalledServiceJournalArgumentsTests
{
    [TestMethod]
    public void Existing_journal_is_selected_without_modifying_it()
    {
        string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Temp", "XisuraInstalledArgs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        string journal = Path.Combine(root, "control-execution.json");
        File.WriteAllText(journal, "original");
        try
        {
            const string exe = @"C:\Program Files\XISURA\Jiaolong.Service.exe";
            Assert.AreEqual(root, InstalledServiceJournalArguments.Parse($"\"{exe}\" --control-journal-root \"{root}\"", exe));
            Assert.IsNull(InstalledServiceJournalArguments.Parse($"\"{exe}\"", exe));
            Assert.AreEqual("original", File.ReadAllText(journal));
        }
        finally { File.Delete(journal); Directory.Delete(root); }
    }

    [TestMethod]
    public void Ambiguous_or_unexpected_command_lines_are_rejected()
    {
        const string exe = @"C:\Program Files\XISURA\Jiaolong.Service.exe";
        string[] invalid =
        [
            exe, $"\"{exe}\" --environment Production", $"\"{exe}\" --control-journal-root",
            $"\"{exe}\" --control-journal-root \"%TEMP%\"", $"\"{exe}\" --control-journal-root \"C:\\a\" --extra",
            $"\"{exe}\" --control-journal-root \"C:\\a", "\"C:\\other.exe\"",
            $"\"{exe}\" --control-journal-root \"C:\\folder:stream\"", $"\"{exe}\"\n",
            $"\"{exe}\" --control-journal-root \"C:\\dir\\\""
        ];
        foreach (string command in invalid)
            Assert.Throws<Exception>(() => InstalledServiceJournalArguments.Parse(command, exe), command);
    }
}
