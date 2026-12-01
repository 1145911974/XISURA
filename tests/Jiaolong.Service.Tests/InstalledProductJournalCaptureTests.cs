using Jiaolong.Service.Installation;

namespace Jiaolong.Service.Tests;

[TestClass]
public sealed class InstalledProductJournalCaptureTests
{
    [TestMethod]
    public void Captures_only_matching_product_service_and_existing_journal()
    {
        string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Temp", "XisuraProductCapture-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        string journal = Path.Combine(root, "control-execution.json");
        File.WriteAllText(journal, "original");
        const string exe = @"C:\Program Files\XISURA\Jiaolong.Service.exe";
        try
        {
            Assert.AreEqual(root, InstalledProductJournalCapture.Capture(
                () => exe, () => $"\"{exe}\" --control-journal-root \"{root}\""));
            Assert.IsNull(InstalledProductJournalCapture.Capture(() => exe, () => $"\"{exe}\""));
            Assert.AreEqual("original", File.ReadAllText(journal));
            Assert.Throws<ArgumentException>(() => InstalledProductJournalCapture.Capture(
                () => exe, () => $"\"C:\\Other\\Jiaolong.Service.exe\" --control-journal-root \"{root}\""));
            Assert.Throws<InvalidDataException>(() => InstalledProductJournalCapture.Capture(
                () => "", () => $"\"{exe}\""));
        }
        finally { File.Delete(journal); Directory.Delete(root); }
    }

    [TestMethod]
    public void Missing_product_component_is_rejected()
    {
        Assert.Throws<InvalidDataException>(() => InstalledProductJournalCapture.GetComponentPath(
            Guid.NewGuid(), Guid.NewGuid()));
        Assert.Throws<InvalidDataException>(() => InstalledProductJournalCapture.Capture(Guid.NewGuid()));
    }

    [TestMethod]
    public void Product_must_belong_to_the_expected_upgrade_family()
    {
        Assert.IsFalse(InstalledProductJournalCapture.IsRelatedProduct(Guid.NewGuid(), Guid.NewGuid()));
        Assert.ThrowsExactly<ArgumentException>(() => InstalledProductJournalCapture.IsRelatedProduct(Guid.Empty, Guid.NewGuid()));
        Assert.ThrowsExactly<ArgumentException>(() => InstalledProductJournalCapture.IsRelatedProduct(Guid.NewGuid(), Guid.Empty));
    }
}
