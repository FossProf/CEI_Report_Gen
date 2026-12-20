using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using CEI.ReportGenerator.App.Services;
using CEI.ReportGenerator.Core.Models;

internal static class OpenMeteoCultureChecks
{
    private static readonly string[] CultureNames = ["en-US", "en-GB", "de-DE", "fr-FR", "tr-TR", "ar-SA", "Invariant"];
    private static readonly ProjectCoordinates Coordinates = new(38.2115, -85.5565, "America/New_York");
    private static readonly ProjectCoordinates HighPrecisionCoordinates = new(38.211567, -85.556543, "America/New_York");

    public static async Task RunAsync()
    {
        Console.WriteLine("\n== Open-Meteo culture contracts ==");
        await RunFixedDateMatrixAsync();
        await RunPrecisionMatrixAsync();
        await RunTimestampFormatChecksAsync();
        await RunCurrentCacheChecksAsync();
        await RunHistoricalCacheCultureChecksAsync();
        await RunHistoricalCacheKeyChecksAsync();
        await RunFailureChecksAsync();
    }

    private static async Task RunFixedDateMatrixAsync()
    {
        var dates = new[]
        {
            (new DateTime(2024, 2, 3), "2024-02-03"),
            (new DateTime(2024, 2, 29), "2024-02-29"),
            (new DateTime(2024, 11, 23), "2024-11-23"),
            (new DateTime(2025, 1, 1), "2025-01-01")
        };

        foreach (var cultureName in CultureNames)
        {
            await WithCultureAsync(cultureName, async () =>
            {
                if (cultureName == "ar-SA")
                {
                    CompatibilityChecks.Assert(CurrentTestCulture(cultureName).DateTimeFormat.Calendar is UmAlQuraCalendar, "ar-SA uses the expected non-Gregorian Um Al Qura calendar");
                }

                foreach (var (date, isoDate) in dates)
                {
                    using var handler = new CapturingHandler(_ => Json($"{{\"hourly\":{{\"time\":[\"{isoDate}T07:00\"],\"temperature_2m\":[70]}}}}"));
                    using var httpClient = new HttpClient(handler);
                    var service = new OpenMeteoProjectTemperatureService(httpClient);
                    var result = await service.GetHistoricalDaytimeAverageAsync(Coordinates, date, 7, 17, CancellationToken.None);
                    var uri = handler.Requests.Single();
                    var expected = $"https://archive-api.open-meteo.com/v1/archive?latitude=38.2115&longitude=-85.5565&start_date={isoDate}&end_date={isoDate}&hourly=temperature_2m&temperature_unit=fahrenheit&timezone=America%2FNew_York";
                    CompatibilityChecks.Assert(result.RoundedTemperatureFahrenheit == 70, $"{cultureName}: {isoDate} historical result remains 70°F");
                    CompatibilityChecks.Assert(uri.AbsoluteUri == expected, $"{cultureName}: {isoDate} uses literal Gregorian start and end dates");
                    CompatibilityChecks.Assert(handler.RequestCount == 1, $"{cultureName}: {isoDate} request is not hidden by a cache entry");
                }
            });
        }
    }

    private static async Task RunPrecisionMatrixAsync()
    {
        foreach (var cultureName in new[] { "en-US", "de-DE", "ar-SA" })
        {
            await WithCultureAsync(cultureName, async () =>
            {
                if (cultureName == "ar-SA")
                {
                    CompatibilityChecks.Assert(CurrentTestCulture(cultureName).DateTimeFormat.Calendar is UmAlQuraCalendar, "precision matrix confirms ar-SA non-Gregorian calendar");
                }

                using (var currentHandler = new CapturingHandler(_ => Json("{\"current\":{\"temperature_2m\":72}}")))
                using (var currentClient = new HttpClient(currentHandler))
                {
                    var service = new OpenMeteoProjectTemperatureService(currentClient);
                    await service.GetCurrentTemperatureAsync(HighPrecisionCoordinates, CancellationToken.None);
                    CompatibilityChecks.Assert(currentHandler.Requests.Single().AbsoluteUri == "https://api.open-meteo.com/v1/forecast?latitude=38.211567&longitude=-85.556543&current=temperature_2m&temperature_unit=fahrenheit&timezone=America%2FNew_York", $"{cultureName}: current URI preserves six-decimal coordinates and signs");
                }

                using (var historicalHandler = new CapturingHandler(_ => Json("{\"hourly\":{\"time\":[\"2024-02-03T07:00\"],\"temperature_2m\":[70]}}")))
                using (var historicalClient = new HttpClient(historicalHandler))
                {
                    var service = new OpenMeteoProjectTemperatureService(historicalClient);
                    await service.GetHistoricalDaytimeAverageAsync(HighPrecisionCoordinates, new DateTime(2024, 2, 3), 7, 17, CancellationToken.None);
                    CompatibilityChecks.Assert(historicalHandler.Requests.Single().AbsoluteUri == "https://archive-api.open-meteo.com/v1/archive?latitude=38.211567&longitude=-85.556543&start_date=2024-02-03&end_date=2024-02-03&hourly=temperature_2m&temperature_unit=fahrenheit&timezone=America%2FNew_York", $"{cultureName}: historical URI preserves six-decimal coordinates and signs");
                }

                using var keyHandler = new CapturingHandler(_ => Json("{\"current\":{\"temperature_2m\":72}}"));
                using var keyClient = new HttpClient(keyHandler);
                var keyService = new OpenMeteoProjectTemperatureService(keyClient);
                await keyService.GetCurrentTemperatureAsync(HighPrecisionCoordinates, CancellationToken.None);
                await keyService.GetCurrentTemperatureAsync(HighPrecisionCoordinates, CancellationToken.None);
                CompatibilityChecks.Assert(keyHandler.RequestCount == 1, $"{cultureName}: cache key retains existing four-decimal precision behavior");
            });
        }
    }

    private static async Task RunTimestampFormatChecksAsync()
    {
        await WithCultureAsync("ar-SA", async () =>
        {
            using var handler = new CapturingHandler(_ => Json("{\"hourly\":{\"time\":[\"2024-02-03T06:59\",\"2024-02-03T07:00\",\"2024-02-03T12:34:56\",\"2024-02-03T17:59:59\",\"2024-02-03T18:00\",\"2024-02-30T12:00\",\"malformed\"],\"temperature_2m\":[10,70,80,90,100,999,999]}}"));
            using var client = new HttpClient(handler);
            var service = new OpenMeteoProjectTemperatureService(client);
            var result = await service.GetHistoricalDaytimeAverageAsync(Coordinates, new DateTime(2024, 2, 3), 7, 17, CancellationToken.None);
            CompatibilityChecks.Assert(result.RoundedTemperatureFahrenheit == 80, "minute and second ISO timestamps use inclusive project-local hour filtering");
            CompatibilityChecks.Assert(handler.RequestCount == 1, "timestamp format coverage uses one deterministic request");
        });
    }

    private static async Task RunCurrentCacheChecksAsync()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            var time = new CultureTestTimeProvider(new DateTimeOffset(2026, 8, 10, 12, 0, 0, TimeSpan.Zero));
            using var handler = new CapturingHandler(_ => Json("{\"current\":{\"temperature_2m\":72}}"));
            using var client = new HttpClient(handler);
            var service = new OpenMeteoProjectTemperatureService(client, time);
            SetCulture("en-US");
            var first = await service.GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
            SetCulture("de-DE");
            var second = await service.GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
            CompatibilityChecks.Assert(first.RoundedTemperatureFahrenheit == 72 && second.RoundedTemperatureFahrenheit == 72, "en-US to de-DE current cache transition preserves the temperature");
            CompatibilityChecks.Assert(handler.RequestCount == 1, "en-US to de-DE current cache transition makes one request");

            using var expiryHandler = new CapturingHandler(_ => Json("{\"current\":{\"temperature_2m\":72}}"));
            using var expiryClient = new HttpClient(expiryHandler);
            var expiryService = new OpenMeteoProjectTemperatureService(expiryClient, time);
            await expiryService.GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
            time.Advance(TimeSpan.FromMinutes(10));
            var refreshed = await expiryService.GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
            CompatibilityChecks.Assert(refreshed.RoundedTemperatureFahrenheit == 72, "current cache ten-minute boundary returns the refreshed value");
            CompatibilityChecks.Assert(expiryHandler.RequestCount == 2, "current cache ten-minute boundary performs a refresh");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    private static async Task RunHistoricalCacheCultureChecksAsync()
    {
        foreach (var (firstCulture, secondCulture) in new[] { ("en-US", "de-DE"), ("en-US", "ar-SA") })
        {
            var originalCulture = CultureInfo.CurrentCulture;
            var originalUiCulture = CultureInfo.CurrentUICulture;
            try
            {
                using var handler = new CapturingHandler(_ => Json("{\"hourly\":{\"time\":[\"2024-02-03T07:00\"],\"temperature_2m\":[70]}}"));
                using var client = new HttpClient(handler);
                var service = new OpenMeteoProjectTemperatureService(client);
                SetCulture(firstCulture);
                var first = await service.GetHistoricalDaytimeAverageAsync(Coordinates, new DateTime(2024, 2, 3), 7, 17, CancellationToken.None);
                SetCulture(secondCulture);
                var second = await service.GetHistoricalDaytimeAverageAsync(Coordinates, new DateTime(2024, 2, 3), 7, 17, CancellationToken.None);
                CompatibilityChecks.Assert(first.RoundedTemperatureFahrenheit == 70 && second.RoundedTemperatureFahrenheit == 70, $"{firstCulture} to {secondCulture} historical cache transition preserves the temperature");
                CompatibilityChecks.Assert(handler.RequestCount == 1, $"{firstCulture} to {secondCulture} historical cache transition makes one request");
                if (secondCulture == "ar-SA")
                {
                    CompatibilityChecks.Assert(CurrentTestCulture(secondCulture).DateTimeFormat.Calendar is UmAlQuraCalendar, "historical cache transition confirms ar-SA non-Gregorian calendar");
                }
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
                CultureInfo.CurrentUICulture = originalUiCulture;
            }
        }
    }

    private static async Task RunHistoricalCacheKeyChecksAsync()
    {
        await RunKeyDifferentiationAsync("inspection date", (coordinates, date, start, end) => (coordinates, date.AddDays(1), start, end));
        await RunKeyDifferentiationAsync("start hour", (coordinates, date, start, end) => (coordinates, date, start + 1, end));
        await RunKeyDifferentiationAsync("end hour", (coordinates, date, start, end) => (coordinates, date, start, end - 1));
        await RunKeyDifferentiationAsync("timezone", (coordinates, date, start, end) => (new ProjectCoordinates(coordinates.Latitude, coordinates.Longitude, "UTC"), date, start, end));
        await RunKeyDifferentiationAsync("coordinates at cache precision", (coordinates, date, start, end) => (new ProjectCoordinates(38.2116, coordinates.Longitude, coordinates.TimeZoneId), date, start, end));
    }

    private static async Task RunKeyDifferentiationAsync(string label, Func<ProjectCoordinates, DateTime, int, int, (ProjectCoordinates Coordinates, DateTime Date, int Start, int End)> change)
    {
        using var handler = new CapturingHandler(_ => Json("{\"hourly\":{\"time\":[\"2024-02-03T07:00\",\"2024-02-03T08:00\"],\"temperature_2m\":[70,70]}}"));
        using var client = new HttpClient(handler);
        var service = new OpenMeteoProjectTemperatureService(client);
        var baseResult = await service.GetHistoricalDaytimeAverageAsync(Coordinates, new DateTime(2024, 2, 3), 7, 17, CancellationToken.None);
        var changed = change(Coordinates, new DateTime(2024, 2, 3), 7, 17);
        var changedResult = await service.GetHistoricalDaytimeAverageAsync(changed.Coordinates, changed.Date, changed.Start, changed.End, CancellationToken.None);
        var repeatedBase = await service.GetHistoricalDaytimeAverageAsync(Coordinates, new DateTime(2024, 2, 3), 7, 17, CancellationToken.None);
        CompatibilityChecks.Assert(baseResult.RoundedTemperatureFahrenheit == 70 && changedResult.RoundedTemperatureFahrenheit == 70 && repeatedBase.RoundedTemperatureFahrenheit == 70, $"historical cache {label} keeps successful results");
        CompatibilityChecks.Assert(handler.RequestCount == 2, $"historical cache {label} creates one distinct entry and reuses the base entry");
    }

    private static async Task RunFailureChecksAsync()
    {
        using (var httpFailureHandler = new CapturingHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)))
        using (var httpFailureClient = new HttpClient(httpFailureHandler))
        {
            var result = await new OpenMeteoProjectTemperatureService(httpFailureClient).GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
            CompatibilityChecks.Assert(!result.IsSuccess, "HTTP failure keeps manual-entry fallback behavior");
        }

        using (var malformedHandler = new CapturingHandler(_ => Json("not-json")))
        using (var malformedClient = new HttpClient(malformedHandler))
        {
            var result = await new OpenMeteoProjectTemperatureService(malformedClient).GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
            CompatibilityChecks.Assert(!result.IsSuccess, "malformed JSON keeps manual-entry fallback behavior");
        }

        using (var missingHandler = new CapturingHandler(_ => Json("{\"current\":{}}")))
        using (var missingClient = new HttpClient(missingHandler))
        {
            var result = await new OpenMeteoProjectTemperatureService(missingClient).GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
            CompatibilityChecks.Assert(!result.IsSuccess, "missing current temperature keeps manual-entry fallback behavior");
        }

        using (var emptyHandler = new CapturingHandler(_ => Json("{\"hourly\":{\"time\":[\"bad\"],\"temperature_2m\":[70]}}")))
        using (var emptyClient = new HttpClient(emptyHandler))
        {
            var result = await new OpenMeteoProjectTemperatureService(emptyClient).GetHistoricalDaytimeAverageAsync(Coordinates, new DateTime(2024, 2, 3), 7, 17, CancellationToken.None);
            CompatibilityChecks.Assert(!result.IsSuccess, "no valid historical timestamps keeps manual-entry fallback behavior");
        }

        using var cancellationHandler = new CancellationHandler();
        using var cancellationClient = new HttpClient(cancellationHandler);
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();
        var propagated = false;
        try
        {
            await new OpenMeteoProjectTemperatureService(cancellationClient).GetCurrentTemperatureAsync(Coordinates, cancellationSource.Token);
        }
        catch (OperationCanceledException)
        {
            propagated = true;
        }

        CompatibilityChecks.Assert(propagated, "cancellation remains OperationCanceledException");
    }

    private static async Task WithCultureAsync(string cultureName, Func<Task> action)
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            SetCulture(cultureName);
            await action();
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    private static void SetCulture(string cultureName)
    {
        var culture = cultureName == "Invariant" ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(cultureName);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    private static CultureInfo CurrentTestCulture(string cultureName)
        => cultureName == "Invariant" ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(cultureName);

    private static HttpResponseMessage Json(string json)
        => new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class CapturingHandler(Func<Uri, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = [];
        public int RequestCount => Requests.Count;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!);
            return Task.FromResult(responseFactory(request.RequestUri!));
        }
    }

    private sealed class CancellationHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromCanceled<HttpResponseMessage>(cancellationToken);
    }

    private sealed class CultureTestTimeProvider(DateTimeOffset initialUtcNow) : TimeProvider
    {
        private DateTimeOffset _utcNow = initialUtcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan amount) => _utcNow = _utcNow.Add(amount);
    }
}
