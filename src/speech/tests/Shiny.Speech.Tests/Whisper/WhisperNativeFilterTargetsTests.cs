using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Shiny.Speech.Tests.Whisper;

/// <summary>
/// Runs the package's buildTransitive targets through MSBuild against fake Whisper.net.Runtime items, for
/// each kind of consuming project, and checks which natives survive and where they land.
/// </summary>
public class WhisperNativeFilterTargetsTests
{
    static readonly string[] Folders = ["macos-arm64", "macos-x64", "linux-x64", "linux-arm64", "win-x64", "win-arm64"];

    [Test]
    [Arguments("net11.0-macos", "osx-arm64", "macos-arm64")]
    [Arguments("net11.0-macos", "osx-x64", "macos-x64")]
    [Arguments("net11.0-macos", "", "macos-arm64,macos-x64")]
    [Arguments("net11.0-ios", "ios-arm64", "")]
    [Arguments("net11.0-maccatalyst", "maccatalyst-arm64", "")]
    [Arguments("net11.0-android", "android-arm64", "")]
    [Arguments("net11.0-windows10.0.19041.0", "win-arm64", "win-arm64")]
    [Arguments("net11.0-windows10.0.19041.0", "", "win-x64,win-arm64")]
    [Arguments("net10.0", "", "macos-arm64,macos-x64,linux-x64,linux-arm64,win-x64,win-arm64")]
    [Arguments("net10.0", "osx-arm64", "macos-arm64")]
    [Arguments("net10.0", "linux-arm64", "linux-arm64")]
    public async Task KeepsOnlyTheConsumersNatives(string targetFramework, string runtimeIdentifier, string expectedFolders)
    {
        var result = await RunAsync(targetFramework, runtimeIdentifier);
        var expected = expectedFolders.Split(',', StringSplitOptions.RemoveEmptyEntries).Order().ToArray();

        await Assert.That(result.PublishFolders.Order().ToArray()).IsEquivalentTo(expected);
        await Assert.That(result.OutputFolders.Order().ToArray()).IsEquivalentTo(expected);

        // Files that aren't Whisper natives are never touched.
        await Assert.That(result.Publish.Any(x => x.GetProperty("Filename").GetString() == "libother")).IsTrue();
    }

    [Test]
    public async Task MacOSCopiesNativesVerbatimIntoMonoBundleRuntimes()
    {
        var result = await RunAsync("net11.0-macos", "osx-arm64");
        var whisper = result.Publish.Where(IsWhisperNative).ToList();

        await Assert.That(whisper).IsNotEmpty();
        foreach (var item in whisper)
        {
            // "Assembly" = copied as a plain file next to Whisper.net.dll, not linked or re-identified.
            await Assert.That(item.GetProperty("PublishFolderType").GetString()).IsEqualTo("Assembly");
            await Assert.That(item.GetProperty("RelativePath").GetString())
                .IsEqualTo($"runtimes/macos-arm64/{item.GetProperty("Filename").GetString()}.dylib");
        }

        // ggml-metal.metal would land in the bundle root and break codesign.
        await Assert.That(result.Publish.Any(x => x.GetProperty("Extension").GetString() == ".metal")).IsFalse();
    }

    [Test]
    public async Task OptOutKeepsEverything()
    {
        var result = await RunAsync("net11.0-macos", "osx-arm64", "<ShinyWhisperFilterNatives>false</ShinyWhisperFilterNatives>");
        await Assert.That(result.PublishFolders.Count).IsEqualTo(Folders.Length);
    }

    static bool IsWhisperNative(JsonElement item)
        => item.GetProperty("FullPath").GetString()!.Contains("whisper.net.runtime", StringComparison.OrdinalIgnoreCase)
            && item.GetProperty("Extension").GetString() is ".dylib" or ".so" or ".dll";

    static string FolderOf(JsonElement item)
        => Path.GetFileName(Path.GetDirectoryName(item.GetProperty("FullPath").GetString()))!;

    sealed record Result(List<JsonElement> Publish, List<JsonElement> Output)
    {
        public List<string> PublishFolders => this.Publish.Where(IsWhisperNative).Select(FolderOf).Distinct().ToList();
        public List<string> OutputFolders => this.Output.Where(IsWhisperNative).Select(FolderOf).Distinct().ToList();
    }

    static async Task<Result> RunAsync(string targetFramework, string runtimeIdentifier, string extraProperties = "")
    {
        var directory = Path.Combine(Path.GetTempPath(), "shiny-whisper-targets", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var packages = Path.Combine(directory, "packages");
            var items = Folders
                .Select(folder => Path.Combine(packages, "whisper.net.runtime", "1.9.1", "build", folder, folder.StartsWith("win") ? "whisper.dll" : folder.StartsWith("linux") ? "libwhisper.so" : "libwhisper.dylib"))
                .Append(Path.Combine(packages, "whisper.net.runtime.metal", "1.9.1", "build", "ggml-metal.metal"))
                .Append(Path.Combine(packages, "other", "1.0.0", "build", "macos-x64", "libother.dylib"))
                .Select(path => $"<_Fake Include=\"{path}\" />");

            var project = $"""
                <Project>
                  <PropertyGroup>
                    <TargetFramework>{targetFramework}</TargetFramework>
                    <RuntimeIdentifier>{runtimeIdentifier}</RuntimeIdentifier>
                    {extraProperties}
                  </PropertyGroup>
                  <ItemGroup>
                    {String.Join(Environment.NewLine, items)}
                  </ItemGroup>
                  <Target Name="ComputeResolvedFilesToPublishList">
                    <ItemGroup><ResolvedFileToPublish Include="@(_Fake)" /></ItemGroup>
                  </Target>
                  <Target Name="GetCopyToOutputDirectoryItems">
                    <ItemGroup><_SourceItemsToCopyToOutputDirectory Include="@(_Fake)" /></ItemGroup>
                  </Target>
                  <Target Name="Run" DependsOnTargets="ComputeResolvedFilesToPublishList;GetCopyToOutputDirectoryItems" />
                  <Import Project="{TargetsFile()}" />
                </Project>
                """;

            var projectPath = Path.Combine(directory, "probe.proj");
            await File.WriteAllTextAsync(projectPath, project);

            var info = new ProcessStartInfo("dotnet", ["msbuild", projectPath, "-t:Run", "-nologo", "-getItem:ResolvedFileToPublish", "-getItem:_SourceItemsToCopyToOutputDirectory"])
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            using var process = Process.Start(info)!;
            var stdout = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"MSBuild failed:{Environment.NewLine}{stdout}");

            using var json = JsonDocument.Parse(stdout[stdout.IndexOf('{')..]);
            var itemsElement = json.RootElement.GetProperty("Items");
            return new Result(
                Read(itemsElement, "ResolvedFileToPublish"),
                Read(itemsElement, "_SourceItemsToCopyToOutputDirectory")
            );
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    static List<JsonElement> Read(JsonElement items, string name)
        => items.TryGetProperty(name, out var list)
            ? list.EnumerateArray().Select(x => x.Clone()).ToList()
            : [];

    static string TargetsFile([CallerFilePath] string thisFile = "")
    {
        // tests/Shiny.Speech.Tests/Whisper/ -> src/speech/Shiny.Speech.Whisper/buildTransitive/
        var speech = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", ".."));
        return Path.Combine(speech, "Shiny.Speech.Whisper", "buildTransitive", "Shiny.Speech.Whisper.targets");
    }
}
