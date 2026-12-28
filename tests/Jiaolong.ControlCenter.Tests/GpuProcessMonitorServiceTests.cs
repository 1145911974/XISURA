using Jiaolong_ControlCenter.Services;

namespace Jiaolong.ControlCenter.Tests;

[TestClass]
public sealed class GpuProcessMonitorServiceTests
{
    [TestMethod]
    public void ParsePmonOutput_parses_graphics_compute_and_merges_duplicate_pids()
    {
        string raw = """
            # gpu        pid   type     sm    mem    enc    dec     fb   command
            # Idx          #    C/G      %      %      %      %     MB   command
                0       1240      G      5      2      -      -    412   dwm.exe
                0       4812      C      0      0      -      -    820   C:\Tools\ollama_llama_server.exe
                0       4812      G      1      0      -      -    128   ollama_llama_server.exe
                0          -      -      -      -      -      -      -   -
            """;

        var list = GpuProcessMonitorService.ParsePmonOutput(raw);
        Assert.AreEqual(2, list.Count);
        Assert.AreEqual(4812, list[0].Pid);
        Assert.AreEqual("ollama_llama_server.exe", list[0].ProcessName);
        Assert.AreEqual("C+G", list[0].Kind);
        Assert.AreEqual(820, list[0].MemoryMb);

        Assert.AreEqual(1240, list[1].Pid);
        Assert.AreEqual("dwm.exe", list[1].ProcessName);
        Assert.AreEqual("G", list[1].Kind);
        Assert.AreEqual(412, list[1].MemoryMb);
    }

    [TestMethod]
    public void ParseComputeAppsOutput_extracts_filename_and_handles_na_memory()
    {
        string raw = """
            9012, C:\Games\Cyberpunk2077.exe, [N/A]
            3310, D:\AI\python.exe, 2048
            invalid_line
            """;

        var list = GpuProcessMonitorService.ParseComputeAppsOutput(raw);
        Assert.AreEqual(2, list.Count);
        Assert.AreEqual(9012, list[0].Pid);
        Assert.AreEqual("Cyberpunk2077.exe", list[0].ProcessName);
        Assert.IsNull(list[0].MemoryMb);

        Assert.AreEqual(3310, list[1].Pid);
        Assert.AreEqual("python.exe", list[1].ProcessName);
        Assert.AreEqual(2048, list[1].MemoryMb);
    }

    [TestMethod]
    public void MergeProcessLists_upgrades_kind_to_combined_and_keeps_max_vram()
    {
        var pmon = new[]
        {
            new DgpuProcessEntry(100, "chrome.exe", "G", 256),
            new DgpuProcessEntry(200, "blender.exe", "G", 512)
        };
        var compute = new[]
        {
            new DgpuProcessEntry(200, "blender.exe", "C", 1536),
            new DgpuProcessEntry(300, "nvcontainer.exe", "C", null)
        };

        var merged = GpuProcessMonitorService.MergeProcessLists(pmon, compute);
        Assert.AreEqual(3, merged.Count);
        Assert.AreEqual(200, merged[0].Pid);
        Assert.AreEqual("C+G", merged[0].Kind);
        Assert.AreEqual(1536, merged[0].MemoryMb);
        Assert.AreEqual(100, merged[1].Pid);
        Assert.AreEqual(300, merged[2].Pid);
    }
}
