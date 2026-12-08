using System.Globalization;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Maps;

namespace LocationTracker;

public partial class MainPage : ContentPage
{
    private static readonly TimeSpan SampleInterval = TimeSpan.FromSeconds(30);
    private const int MaximumDisplayedLocations = 300;
    private const double HeatRadiusMeters = 120;

    private readonly LocationDatabaseService _database = new();
    private CancellationTokenSource? _trackingCancellation;
    private IReadOnlyList<LocationRecord> _savedLocations = Array.Empty<LocationRecord>();

    public MainPage()
    {
        InitializeComponent();
        LocationMap.MoveToRegion(MapSpan.FromCenterAndRadius(
            new Location(39.5, -98.35),
            Distance.FromKilometers(1400)));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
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
            LocationMap.MapElements.Clear();
            return;
        }

        var latest = _savedLocations[0];
        LastLocationLabel.Text = latest.CapturedAtUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
        RenderHeatMap();
    }

    private void RenderHeatMap()
    {
        // The Maps control has no native heat layer, so density is shown with overlapping translucent circles.
        var displayedLocations = _savedLocations.Take(MaximumDisplayedLocations).ToArray();
        LocationMap.MapElements.Clear();

        foreach (var location in displayedLocations)
        {
            var nearbyCount = displayedLocations.Count(other =>
                DistanceInMeters(location.Latitude, location.Longitude, other.Latitude, other.Longitude)
                <= HeatRadiusMeters);
            var opacity = Math.Clamp(35 + nearbyCount * 18, 35, 145);

            LocationMap.MapElements.Add(new Circle
            {
                Center = new Location(location.Latitude, location.Longitude),
                Radius = Distance.FromMeters(HeatRadiusMeters),
                StrokeColor = Color.FromArgb("#70E65100"),
                StrokeWidth = 1,
                FillColor = Color.FromArgb($"#{opacity:X2}FF5722")
            });
        }

        var mostRecent = displayedLocations[0];
        LocationMap.MoveToRegion(MapSpan.FromCenterAndRadius(
            new Location(mostRecent.Latitude, mostRecent.Longitude),
            Distance.FromKilometers(1)));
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

    private static double DistanceInMeters(
        double latitude1,
        double longitude1,
        double latitude2,
        double longitude2)
    {
        const double earthRadiusMeters = 6_371_000;
        var latitudeDelta = DegreesToRadians(latitude2 - latitude1);
        var longitudeDelta = DegreesToRadians(longitude2 - longitude1);
        var a = Math.Pow(Math.Sin(latitudeDelta / 2), 2)
                + Math.Cos(DegreesToRadians(latitude1))
                * Math.Cos(DegreesToRadians(latitude2))
                * Math.Pow(Math.Sin(longitudeDelta / 2), 2);

        return earthRadiusMeters * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;
}
