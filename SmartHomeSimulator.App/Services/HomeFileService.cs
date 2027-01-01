using System.IO;
using SmartHomeSimulator.Core;
using SmartHomeSimulator.Core.Persistence;

namespace SmartHomeSimulator.App.Services;

public class HomeFileService
{
    private readonly HomeJsonSerializer _serializer = new();

    public SmartHome Load(string path)
    {
        return _serializer.Deserialize(File.ReadAllText(path));
    }

    public void Save(string path, SmartHome home)
    {
        ArgumentNullException.ThrowIfNull(home);
        WriteConfiguration(path, _serializer.Serialize(home));
    }

    private static void WriteConfiguration(string path, string json)
    {
        var temporaryPath = Path.Combine(Path.GetDirectoryName(path)!, $".{Guid.NewGuid():N}.tmp");
        var temporaryFileCreated = false;
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                temporaryFileCreated = true;
                using var writer = new StreamWriter(stream);
                writer.Write(json);
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, path, overwrite: true);
            temporaryFileCreated = false;
        }
        finally
        {
            if (temporaryFileCreated)
            {
                File.Delete(temporaryPath);
            }
        }
    }
}
