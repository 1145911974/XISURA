namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class TestSourceRootTests
{
    [TestMethod]
    public void Build_metadata_locates_sources_independently_of_output_directory()
    {
        string root = TestSourceRoot.Resolve(null);
        Assert.IsTrue(File.Exists(Path.Combine(root, "Jiaolong.ControlCenter.slnx")));
        Assert.IsTrue(Directory.Exists(Path.Combine(root, "src", "Jiaolong.ControlCenter")));
        Assert.AreEqual(root, TestSourceRoot.Resolve(root));
    }

    [TestMethod]
    public void Invalid_explicit_override_fails_instead_of_silently_testing_another_checkout()
    {
        Assert.ThrowsExactly<DirectoryNotFoundException>(() => TestSourceRoot.Resolve(AppContext.BaseDirectory));
    }
}
