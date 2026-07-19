namespace ImageConverter.Core.Conversion;

public static class PortablePathSelector
{
    public static string SelectDataDirectory(string applicationDirectory, string profileDataDirectory, bool markerExists, Func<string, bool> canWrite) =>
        markerExists && canWrite(Path.Combine(applicationDirectory, "Data")) ? Path.Combine(applicationDirectory, "Data") : profileDataDirectory;
}
