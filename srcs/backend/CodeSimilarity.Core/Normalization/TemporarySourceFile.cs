using System.Runtime.InteropServices;

namespace CodeSimilarity.Core.Normalization;

internal static class TemporarySourceFile
{
    public static string WriteAndRead(string source)
    {
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.ReadWrite, Options = FileOptions.DeleteOnClose };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        using var stream = new FileStream(path, options);
        // Store UTF-16 code units verbatim so the temp file and coordinate map use the same offsets.
        stream.Write(MemoryMarshal.AsBytes(source.AsSpan()));
        stream.Position = 0;
        return string.Create(source.Length, stream, static (characters, file) => file.ReadExactly(MemoryMarshal.AsBytes(characters)));
    }
}
