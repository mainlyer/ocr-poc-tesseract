namespace OCR;

internal class Program
{
    private static void Main(string[] args)
    {
        if (OperatingSystem.IsLinux())
        {
            ExtractResource("libdl.so", "x64/libdl.so");
            ExtractResource("libgomp.so", "x64/libgomp.so.1");
            ExtractResource("libjpeg.so", "x64/libjpeg.so.62");
            ExtractResource("libpng.so", "x64/libpng16.so.16");
            ExtractResource("libtiff.so", "x64/libtiff.so.6");
            ExtractResource("libleptonica.so", "x64/libleptonica-1.82.0.so");
            ExtractResource("libtesseract.so", "x64/libtesseract50.so");
        }

        ExtractResource("eng.traineddata", "tessdata/eng.traineddata");

        Directory.SetCurrentDirectory(AppContext.BaseDirectory);

        var bytes = File.ReadAllBytes(ExtractResource("sample.png", "sample.png"));

        using var engine = new TesseractEngine(
            Path.Combine(AppContext.BaseDirectory, "tessdata"),
            "eng",
            EngineMode.Default);
        using var image = Pix.LoadFromMemory(bytes);
        using var page = engine.Process(image);

        var text = page.GetText();

        Console.WriteLine(text);
    }

    private static string ExtractResource(string resourceSuffix, string outputFileName)
    {
        var outputPath = Path.Combine(
            AppContext.BaseDirectory,
            outputFileName);

        if (File.Exists(outputPath))
        {
            var fileInfo = new FileInfo(outputPath);

            if (fileInfo.Length > 0)
            {
                return outputPath;
            }            
        }

        var outputDirectory = Path.GetDirectoryName(outputPath);

        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        var assembly = Assembly.GetExecutingAssembly();

        var resourceName = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith(resourceSuffix, StringComparison.Ordinal))
                ?? throw new InvalidOperationException($"Embedded resource '{resourceSuffix}' was not found.");

        using var input = assembly.GetManifestResourceStream(resourceName)!;

        using var output = new FileStream(
            outputPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None);

        input.CopyTo(output);

        output.Flush(true);

        if (OperatingSystem.IsLinux())
        {
            File.SetUnixFileMode(
                outputPath,
                UnixFileMode.UserRead |
                UnixFileMode.UserWrite |
                UnixFileMode.UserExecute |
                UnixFileMode.GroupRead |
                UnixFileMode.GroupExecute |
                UnixFileMode.OtherRead |
                UnixFileMode.OtherExecute);
        }

        return outputPath;
    }
}
