namespace FoundryLocal.Common;

using Microsoft.AI.Foundry.Local;
using Microsoft.Extensions.Logging.Abstractions;

internal static class FoundryLocalManagerFactory
{
    private static readonly SemaphoreSlim InitializationLock = new(1, 1);
    private static FoundryLocalManager? _manager;
    private static string? _appName;
    private static string? _modelPath;

    public static async Task<FoundryLocalManager> GetOrCreateAsync(string appName, string modelPath)
    {
        await InitializationLock.WaitAsync();
        try
        {
            if (_manager is not null)
            {
                if (_appName != appName || _modelPath != modelPath)
                {
                    throw new InvalidOperationException(
                        "FoundryLocalManager has already been initialized with a different configuration.");
                }

                return _manager;
            }

            await FoundryLocalManager.CreateAsync(
                new Configuration
                {
                    AppName = appName,
                    ModelCacheDir = $"{modelPath}\\models",
                    AppDataDir = $"{modelPath}\\appdata"
                },
                NullLogger.Instance);

            _manager = FoundryLocalManager.Instance;
            _appName = appName;
            _modelPath = modelPath;
            return _manager;
        }
        finally
        {
            InitializationLock.Release();
        }
    }
}
