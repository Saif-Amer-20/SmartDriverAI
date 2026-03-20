namespace SmartDriverAI.Infrastructure.Logging;

public sealed class FileLogService
{
    private readonly string _path;

    public FileLogService(string rootPath)
    {
        Directory.CreateDirectory(rootPath);
        _path = Path.Combine(rootPath, "smartdriverai.log");
    }

    public async Task WriteAsync(string message, CancellationToken cancellationToken = default)
    {
        var line = $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}";
        await File.AppendAllTextAsync(_path, line, cancellationToken);
    }

    public async Task<string> ReadRecentAsync(int maxLines = 200, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_path)) return string.Empty;
        using var stream = File.Open(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        var text = await reader.ReadToEndAsync(cancellationToken);
        var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(Environment.NewLine, lines.TakeLast(maxLines));
    }

    public string LogPath => _path;
}
