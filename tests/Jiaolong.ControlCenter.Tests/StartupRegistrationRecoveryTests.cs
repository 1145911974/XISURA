using Jiaolong_ControlCenter.Services;
using Microsoft.Win32;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class StartupRegistrationRecoveryTests
{
    private const string ValueName = "JiaolongControlCenter";

    [TestMethod]
    public void Disable_cannot_remove_the_task_when_the_Run_key_is_not_writable()
    {
        WithKey(key =>
        {
            key.SetValue(ValueName, "old");
            using var readOnly = Registry.CurrentUser.OpenSubKey(key.Name["HKEY_CURRENT_USER\\".Length..], writable: false);
            bool taskRemoved = false;
            Assert.ThrowsExactly<UnauthorizedAccessException>(() => StartupRegistrationService.DisableRegistration(readOnly, () => taskRemoved = true));
            Assert.IsFalse(taskRemoved, "Registry failure must leave the original task intact.");
            Assert.AreEqual("old", key.GetValue(ValueName));
        });
    }

    [TestMethod]
    public void Disable_task_failure_restores_the_unexpanded_Run_value_and_kind()
    {
        WithKey(key =>
        {
            const string original = @"""%ProgramFiles%\Jiaolong Control Center\Jiaolong.ControlCenter.exe"" --old-option";
            key.SetValue(ValueName, original, RegistryValueKind.ExpandString);
            var failure = new IOException("schedulerUnavailable");
            Assert.AreSame(failure, Assert.ThrowsExactly<IOException>(() => StartupRegistrationService.DisableRegistration(key, () =>
            {
                Assert.IsNull(key.GetValue(ValueName));
                throw failure;
            })));
            Assert.AreEqual(original, key.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames));
            Assert.AreEqual(RegistryValueKind.ExpandString, key.GetValueKind(ValueName));
            Assert.AreEqual("keep", key.GetValue("Unrelated"));
        });
    }

    [TestMethod]
    public void Disable_failure_does_not_replace_a_concurrent_Run_change()
    {
        WithKey(key =>
        {
            key.SetValue(ValueName, "old", RegistryValueKind.String);
            var failure = new IOException("schedulerUnavailable");
            var error = Assert.ThrowsExactly<AggregateException>(() => StartupRegistrationService.DisableRegistration(key, () =>
            {
                key.SetValue(ValueName, "user-new", RegistryValueKind.String);
                throw failure;
            }));
            Assert.AreSame(failure, error.InnerExceptions[0]);
            Assert.AreEqual("user-new", key.GetValue(ValueName));
            Assert.AreEqual("keep", key.GetValue("Unrelated"));
        });
    }

    [TestMethod]
    public void Disable_success_removes_only_product_Run_and_no_entry_is_invented_after_failure()
    {
        WithKey(key =>
        {
            key.SetValue(ValueName, "old");
            bool taskRemoved = false;
            StartupRegistrationService.DisableRegistration(key, () => taskRemoved = true);
            Assert.IsTrue(taskRemoved);
            Assert.IsNull(key.GetValue(ValueName));
            Assert.ThrowsExactly<IOException>(() => StartupRegistrationService.DisableRegistration(key, () => throw new IOException()));
            Assert.IsNull(key.GetValue(ValueName));
            Assert.AreEqual("keep", key.GetValue("Unrelated"));
        });
    }

    private static void WithKey(Action<RegistryKey> action)
    {
        string path = @"Software\XisuraStartupRecoveryTests-" + Guid.NewGuid().ToString("N");
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(path, writable: true);
            key.SetValue("Unrelated", "keep");
            action(key);
        }
        finally { Registry.CurrentUser.DeleteSubKey(path, throwOnMissingSubKey: false); }
    }
}
