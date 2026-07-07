namespace TGCLISender;

public class Logger
{
    private readonly string _logPath;
    private readonly bool _enabled;

    public Logger(string logPath, bool enabled)
    {
        _logPath = logPath;
        _enabled = enabled;
        if (_enabled)
        {
            var dir = Path.GetDirectoryName(logPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(logPath, "");
        }
    }

    public void Info(string message) => Log("INFO", message);
    public void Warn(string message) => Log("WARN", message);
    public void Error(string message) => Log("ERROR", message);

    private void Log(string level, string message)
    {
        if (!_enabled) return;
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}";
        try { File.AppendAllText(_logPath, line + Environment.NewLine); }
        catch { /* ignore log errors */ }
    }
}
