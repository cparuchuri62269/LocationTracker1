# Location Tracker

A .NET MAUI sample that records the device's foreground location in a local SQLite database and displays recent samples as translucent circles on a native MAUI map. Overlapping circles become more opaque to approximate a heat map. The database retains all records; the map draws at most the latest 300.

## Run and test

1. Open `LocationTracker.csproj` in Visual Studio with the .NET MAUI workload installed. This project targets .NET 11.
2. For Android, create a Google Maps API key with Maps SDK for Android enabled, then replace `YOUR_GOOGLE_MAPS_API_KEY` in `Platforms/Android/AndroidManifest.xml`. Restrict the key to your Android app and do not publish a real key in a public repository.
3. Select an iOS, Android, Mac Catalyst, or Windows target and run the app. Android and Apple map tiles need network access; Android also needs the API key from step 2.
4. Tap **Start tracking** and grant foreground location permission. A location is sampled immediately and then every 30 seconds while the app screen remains open. Move the test device or simulator location to generate separate points.
5. Tap **Stop tracking**. Reopen the app to confirm saved locations remain in the count and map.

For sandboxed Mac Catalyst builds, location access may also require the `com.apple.security.personal-information.location` entitlement. Configure platform entitlements deliberately before testing on that target.

Tracking deliberately stops when the page is left or the app is closed; background tracking is not implemented. Location history is stored locally in the app's private data directory and is not uploaded.

## Assignment submission checklist

- Submit the C# source and MAUI UI files, including `MainPage.xaml`, `MainPage.xaml.cs`, `LocationRecord.cs`, `LocationDatabaseService.cs`, and `MauiProgram.cs`.
- Include the platform manifest/configuration files, particularly `Platforms/Android/AndroidManifest.xml` and the platform privacy descriptions. Remove or replace the Android API-key placeholder as appropriate; never include a restricted production secret in a public repository.
- Run the app on a device or simulator, create location samples, and capture a screenshot showing the map, saved-location count, and tracking controls. Insert the actual screenshot into the requested Word document; do not use a mockup.
- In the Word document, include the project title, a short description of the SQLite-backed location tracking and heat-map overlay, platform/test details, the screenshot, and the URL to the published GitHub repository.
- Publish the source to a GitHub repository and paste its URL into the document. Check that the repository contains no API keys or other secrets before publishing.
