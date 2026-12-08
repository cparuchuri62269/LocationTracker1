using SQLite;

namespace LocationTracker;

public sealed class LocationDatabaseService
{
    private readonly string _databasePath = Path.Combine(
        FileSystem.AppDataDirectory,
        "location-tracker.db3");
    private readonly SemaphoreSlim _initializationSemaphore = new(1, 1);
    private SQLiteAsyncConnection? _database;

    public async Task SaveLocationAsync(LocationRecord location)
    {
        var database = await GetDatabaseAsync();
        await database.InsertAsync(location);
    }

    public async Task<IReadOnlyList<LocationRecord>> GetLocationsAsync()
    {
        var database = await GetDatabaseAsync();
        return await database.Table<LocationRecord>()
            .OrderByDescending(location => location.CapturedAtUtc)
            .ToListAsync();
    }

    private async Task<SQLiteAsyncConnection> GetDatabaseAsync()
    {
        if (_database is not null)
        {
            return _database;
        }

        await _initializationSemaphore.WaitAsync();
        try
        {
            if (_database is null)
            {
                var database = new SQLiteAsyncConnection(_databasePath);
                await database.CreateTableAsync<LocationRecord>();
                _database = database;
            }

            return _database;
        }
        finally
        {
            _initializationSemaphore.Release();
        }
    }
}
