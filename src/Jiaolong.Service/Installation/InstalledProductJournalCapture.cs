using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace Jiaolong.Service.Installation;

internal static class InstalledProductJournalCapture
{
    internal static bool IsRelatedProduct(Guid product, Guid upgradeFamily)
    {
        if (product == Guid.Empty || upgradeFamily == Guid.Empty) throw new ArgumentException("Product and upgrade family are required.");
        for (uint index = 0; ; index++)
        {
            var candidate = new StringBuilder(39);
            uint status = MsiEnumRelatedProducts(upgradeFamily.ToString("B"), 0, index, candidate);
            if (status == 259) return false;
            if (status != 0) throw new Win32Exception((int)status);
            if (Guid.TryParse(candidate.ToString(), out Guid found) && found == product) return true;
        }
    }

    internal static string? Capture(Guid product)
    {
        if (!IsRelatedProduct(product, new Guid("6D5E0FE5-7C27-4BB5-AE48-CA1A5E7E9B39")))
            throw new InvalidDataException("The installed product is not in the XISURA upgrade family.");
        return Capture(() => GetComponentPath(product, new Guid("8AF0AA5E-6AD4-4BC8-8F2F-B0B5F5D3F43F")),
            () => InstalledServiceConfiguration.ReadCommandLine("JiaolongControlService"));
    }

    internal static string? Capture(Func<string> componentPath, Func<string> serviceCommandLine)
    {
        string executable = componentPath();
        if (!Path.IsPathFullyQualified(executable) ||
            !string.Equals(Path.GetFileName(executable), "Jiaolong.Service.exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The registered service component is not a valid executable path.");
        return InstalledServiceJournalArguments.Parse(serviceCommandLine(), executable);
    }

    internal static string GetComponentPath(Guid product, Guid component)
    {
        if (product == Guid.Empty || component == Guid.Empty) throw new ArgumentException("Product and component are required.");
        var path = new StringBuilder(32768);
        int length = path.Capacity;
        int state = MsiGetComponentPath(product.ToString("B"), component.ToString("B"), path, ref length);
        if (state != 3 || length <= 0 || length >= path.Capacity)
            throw new InvalidDataException("The installed service component is not local or could not be resolved.");
        return path.ToString();
    }

    [DllImport("msi.dll", EntryPoint = "MsiGetComponentPathW", CharSet = CharSet.Unicode)]
    private static extern int MsiGetComponentPath(string product, string component, StringBuilder path, ref int length);
    [DllImport("msi.dll", EntryPoint = "MsiEnumRelatedProductsW", CharSet = CharSet.Unicode)]
    private static extern uint MsiEnumRelatedProducts(string upgradeFamily, uint reserved, uint index, StringBuilder product);
}
