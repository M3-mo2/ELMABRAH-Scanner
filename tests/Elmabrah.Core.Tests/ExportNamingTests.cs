using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ImageMagick;

namespace Elmabrah.Core.Tests;

public sealed class ExportNamingTests
{
    [Fact]
    public void PngPlan_ReplacesTheExtensionAndAddsTheSiblingSuffix()
    {
        using var directory = new TempDirectory();
        var sourcePath = Path.Combine(directory.Path, "photo.jpg");

        var output = ExportPlan.Png.GetOutputPath(sourcePath);

        Assert.Equal(Path.Combine(directory.Path, "photo-enhanced.png"), output);
    }

    [Fact]
    public void JpegAndTiffPlans_UseTheirOwnExtensions()
    {
        using var directory = new TempDirectory();
        var sourcePath = Path.Combine(directory.Path, "photo.png");

        Assert.Equal(
            Path.Combine(directory.Path, "photo-enhanced.jpg"),
            ExportPlan.Jpeg.GetOutputPath(sourcePath));
        Assert.Equal(
            Path.Combine(directory.Path, "photo-enhanced.tiff"),
            ExportPlan.Tiff.GetOutputPath(sourcePath));
    }

    [Fact]
    public async Task Exports_NeverOverwriteAnExistingSibling()
    {
        using var directory = new TempDirectory();
        var sourcePath = Path.Combine(directory.Path, "photo.jpg");
        using var source = TestImages.Normal();
        var sourceBytes = source.ToByteArray(MagickFormat.Png);

        using var enhanced = await new EnhancementPipeline().ProcessAsync(
            new MemoryStream(sourceBytes),
            EnhancementKind.Clahe,
            null,
            CancellationToken.None);

        var writer = new ExportWriter();
        var first = writer.Write(enhanced, sourcePath);
        var second = writer.Write(enhanced, sourcePath);

        Assert.Equal(Path.Combine(directory.Path, "photo-enhanced.png"), first);
        Assert.Equal(Path.Combine(directory.Path, "photo-enhanced-2.png"), second);
        Assert.True(File.Exists(first));
        Assert.True(File.Exists(second));
        Assert.True(new FileInfo(first).Length > 0);
        Assert.True(new FileInfo(second).Length > 0);
    }

    [Fact]
    public async Task ExistingOutput_IsSkippedRatherThanOverwritten()
    {
        using var directory = new TempDirectory();
        var sourcePath = Path.Combine(directory.Path, "scan.jpg");
        var firstPath = Path.Combine(directory.Path, "scan-enhanced.png");
        File.WriteAllText(firstPath, "existing");

        using var source = TestImages.Normal();
        var sourceBytes = source.ToByteArray(MagickFormat.Png);
        using var enhanced = await new EnhancementPipeline().ProcessAsync(
            new MemoryStream(sourceBytes),
            EnhancementKind.Normalize,
            null,
            CancellationToken.None);

        var secondPath = new ExportWriter().Write(enhanced, sourcePath);

        Assert.Equal(Path.Combine(directory.Path, "scan-enhanced-2.png"), secondPath);
        Assert.Equal("existing", File.ReadAllText(firstPath));
    }
}
