using System.Globalization;
using System.Text.Json;
using Microsoft.Maui.Devices.Sensors;

namespace LocationTracker;

public partial class MainPage : ContentPage
{
    private static readonly TimeSpan SampleInterval = TimeSpan.FromSeconds(30);
    private const int MaximumDisplayedLocations = 300;
    private const double HeatRadiusMeters = 120;

    private readonly LocationDatabaseService _database = new();
    private CancellationTokenSource? _trackingCancellation;
    private IReadOnlyList<LocationRecord> _savedLocations = Array.Empty<LocationRecord>();
    private bool _mapSourceInitialized;
    private bool _isMapReady;

    public MainPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            await LoadMapAsync();
            await RefreshLocationsAsync();
        }
        catch (Exception exception)
        {
            StatusLabel.Text = $"Could not load saved locations: {exception.Message}";
        }
    }

    protected override void OnDisappearing()
    {
        StopTracking();
        base.OnDisappearing();
    }

    private async void OnStartTrackingClicked(object? sender, EventArgs e)
    {
        if (_trackingCancellation is not null)
        {
            return;
        }

        try
        {
            var permission = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (permission != PermissionStatus.Granted)
            {
                permission = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            }

            if (permission != PermissionStatus.Granted)
            {
                StatusLabel.Text = "Location permission is required. Enable it in Settings to track.";
                return;
            }

            _trackingCancellation = new CancellationTokenSource();
            SetTrackingState(isTracking: true);
            StatusLabel.Text = "Tracking your location…";
            _ = TrackAsync(_trackingCancellation.Token);
        }
        catch (Exception exception)
        {
            StatusLabel.Text = $"Could not start location tracking: {exception.Message}";
        }
    }

    private void OnStopTrackingClicked(object? sender, EventArgs e) => StopTracking();

    private async Task TrackAsync(CancellationToken cancellationToken)
    {
        try
        {
            await CaptureLocationAsync(cancellationToken);

            using var timer = new PeriodicTimer(SampleInterval);
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                await CaptureLocationAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            StopTracking($"Tracking stopped: {exception.Message}");
        }
    }

    private async Task CaptureLocationAsync(CancellationToken cancellationToken)
    {
        var request = new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(15));
        var location = await Geolocation.Default.GetLocationAsync(request, cancellationToken);
        if (location is null)
        {
            StatusLabel.Text = "Location is temporarily unavailable. Waiting for GPS…";
            return;
        }

        var record = new LocationRecord
        {
            Latitude = location.Latitude,
            Longitude = location.Longitude,
            CapturedAtUtc = DateTime.UtcNow
        };

        await _database.SaveLocationAsync(record);
        await RefreshLocationsAsync();
        StatusLabel.Text = "Tracking your location…";
    }

    private async Task RefreshLocationsAsync()
    {
        _savedLocations = await _database.GetLocationsAsync();
        LocationCountLabel.Text = $"{_savedLocations.Count:N0} {(_savedLocations.Count == 1 ? "location" : "locations")}";

        if (_savedLocations.Count == 0)
        {
            LastLocationLabel.Text = "No locations yet";
            await RenderHeatMapAsync();
            return;
        }

        var latest = _savedLocations[0];
        LastLocationLabel.Text = latest.CapturedAtUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
        await RenderHeatMapAsync();
    }

    private async Task LoadMapAsync()
    {
        if (_mapSourceInitialized)
        {
            return;
        }

        await using var stream = await FileSystem.OpenAppPackageFileAsync("map.html");
        using var reader = new StreamReader(stream);
        LocationMap.Source = new HtmlWebViewSource
        {
            Html = await reader.ReadToEndAsync()
        };
        _mapSourceInitialized = true;
    }

    private async void OnLocationMapNavigated(object? sender, WebNavigatedEventArgs e)
    {
        _isMapReady = e.Result == WebNavigationResult.Success;
        if (!_isMapReady)
        {
            StatusLabel.Text = "Map could not load. Check your internet connection.";
            return;
        }

        try
        {
            await RenderHeatMapAsync();
        }
        catch (Exception exception)
        {
            StatusLabel.Text = $"Could not display saved locations: {exception.Message}";
        }
    }

    private async Task RenderHeatMapAsync()
    {
        if (!_isMapReady)
        {
            return;
        }

        var points = _savedLocations
            .Take(MaximumDisplayedLocations)
            .Select(location => new { latitude = location.Latitude, longitude = location.Longitude });
        var pointsJson = JsonSerializer.Serialize(points);
        await LocationMap.EvaluateJavaScriptAsync($"window.showLocations({pointsJson});");
    }

    private void StopTracking(string? statusMessage = null)
    {
        var cancellation = _trackingCancellation;
        if (cancellation is null)
        {
            return;
        }

        _trackingCancellation = null;
        cancellation.Cancel();
        cancellation.Dispose();
        SetTrackingState(isTracking: false);
        StatusLabel.Text = statusMessage ?? "Tracking stopped";
    }

    private void SetTrackingState(bool isTracking)
    {
        TrackingIndicator.Fill = isTracking ? Color.FromArgb("#16845B") : Color.FromArgb("#718096");
        StartTrackingButton.IsEnabled = !isTracking;
        StopTrackingButton.IsEnabled = isTracking;
    }

}
