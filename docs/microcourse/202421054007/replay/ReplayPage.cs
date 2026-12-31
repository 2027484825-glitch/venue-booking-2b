using System.IO.Compression;
using System.Runtime.CompilerServices;

internal static class ReplayPage
{
    // Prepare only the local teaching page. The original /login handlers stay intact.
    [ModuleInitializer]
    internal static void Prepare()
    {
        using var reader = new StreamReader(typeof(ReplayPage).Assembly.GetManifestResourceStream("ReplayPage")!);
        var html = reader.ReadToEnd();
        var deck = Path.GetFullPath("../output/ppt/B1-中间件管道顺序.pptx");
        if (File.Exists(deck))
        {
            try
            {
                using var file = File.Open(deck, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var zip = new ZipArchive(file, ZipArchiveMode.Read);
                if (zip.GetEntry("ppt/media/image1.png") is { Length: < 6000000 } cover)
                {
                    using var image = cover.Open();
                    using var buffer = new MemoryStream();
                    image.CopyTo(buffer);
                    html = html.Replace("/*cover*/none", "url(data:image/png;base64," +
                        Convert.ToBase64String(buffer.ToArray()) + ")");
                }
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                Console.WriteLine("Cover unavailable. Using the default blue background.");
            }
        }
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "index.html"), html);
        Console.WriteLine("B1 replay: http://127.0.0.1:5291/   (Ctrl+C to stop)");
    }
}
