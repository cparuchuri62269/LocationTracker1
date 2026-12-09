# Location Tracker

A .NET MAUI sample that records the device's foreground location in a local SQLite database and displays recent samples as translucent circles on an OpenStreetMap-backed Leaflet map. Overlapping circles become more opaque to approximate a heat map. The database retains all records; the map draws at most the latest 300.

## Run and test

1. Open `LocationTracker.csproj` in Visual Studio with the .NET MAUI workload installed. This project targets .NET 11.
2. Select an Android target and run the app. Map tiles are provided by OpenStreetMap and require internet access; no Google Maps API key or billing account is needed. The map includes OpenStreetMap attribution.
3. Tap **Start tracking** and grant foreground location permission. A location is sampled immediately and then every 30 seconds while the app screen remains open. Set the emulator location or move the test device to generate separate points.
4. Tap **Stop tracking**. Reopen the app to confirm saved locations remain in the count and map.

For sandboxed Mac Catalyst builds, location access may also require the `com.apple.security.personal-information.location` entitlement. Configure platform entitlements deliberately before testing on that target.

Tracking deliberately stops when the page is left or the app is closed; background tracking is not implemented. Location history is stored locally in the app's private data directory and is not uploaded.

## Assignment submission checklist

- Submit the C# source and MAUI UI files, including `MainPage.xaml`, `MainPage.xaml.cs`, `LocationRecord.cs`, `LocationDatabaseService.cs`, and `MauiProgram.cs`.
- Include the platform manifest/configuration files, particularly `Platforms/Android/AndroidManifest.xml` and the platform privacy descriptions. This keyless map uses Leaflet in a WebView rather than the native .NET MAUI Maps component originally requested; confirm that this is acceptable for the assignment rubric.
- Run the app on a device or simulator, create location samples, and capture a screenshot showing the map, saved-location count, and tracking controls. Insert the actual screenshot into the requested Word document; do not use a mockup.
- In the Word document, include the project title, a short description of the SQLite-backed location tracking and heat-map overlay, platform/test details, the screenshot, and the URL to the published GitHub repository.
- Publish the source to a GitHub repository and paste its URL into the document. Check that the repository contains no API keys or other secrets before publishing.
