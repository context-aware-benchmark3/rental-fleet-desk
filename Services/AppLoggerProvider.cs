namespace RentalFleetDesk.Services;

public sealed class AppLoggerProvider : ILoggerProvider
{
    private readonly string _path;
    private readonly object _sync = new();

    public AppLoggerProvider(string directory)
    {
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "app.log");
    }

    public ILogger CreateLogger(string categoryName) => new AppLogger(this, categoryName);

    internal void Write(string line)
    {
        lock (_sync)
        {
            Console.Out.WriteLine(line);
            File.AppendAllText(_path, line + Environment.NewLine);
        }
    }

    public void Dispose() { }

    private sealed class AppLogger : ILogger
    {
        private readonly AppLoggerProvider _provider;
        private readonly string _category;

        public AppLogger(AppLoggerProvider provider, string category)
        {
            _provider = provider;
            _category = category;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var line = $"{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ss.fffZ} {logLevel.ToString().ToUpperInvariant()} {_category}: {formatter(state, exception)}";
            if (exception != null)
            {
                line += $" | {exception.GetType().Name}: {exception.Message}";
            }
            _provider.Write(line);
        }
    }
}
