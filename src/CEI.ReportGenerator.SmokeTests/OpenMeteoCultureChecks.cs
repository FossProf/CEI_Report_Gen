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
    private static readonly DateTime TestDate = new(2024, 2, 3);

    public static async Task RunAsync()
    {
        Console.WriteLine("\n== Open-Meteo culture contracts ==");
        foreach (var cultureName in CultureNames)
        {
            await RunCultureMatrixAsync(cultureName);
        }

        await RunCacheChecksAsync();
        await RunFailureChecksAsync();
    }

    private static async Task RunCultureMatrixAsync(string cultureName)
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            var culture = cultureName == "Invariant" ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(cultureName);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
            if (cultureName == "ar-SA")
            {
                CompatibilityChecks.Assert(culture.DateTimeFormat.Calendar is UmAlQuraCalendar, "ar-SA uses the expected non-Gregorian Um Al Qura calendar");
            }

            var currentHandler = new CapturingHandler(_ => Json("{\"current\":{\"temperature_2m\":72.4}}"));
            var current = new OpenMeteoProjectTemperatureService(new HttpClient(currentHandler));
            var currentResult = await current.GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
            var currentUri = currentHandler.Requests.Single();
            CompatibilityChecks.Assert(currentResult.TemperatureFahrenheit == 72.4, $"{cultureName}: current Fahrenheit value preserved");
            CompatibilityChecks.Assert(currentUri.AbsoluteUri == "https://api.open-meteo.com/v1/forecast?latitude=38.2115&longitude=-85.5565&current=temperature_2m&temperature_unit=fahrenheit&timezone=America%2FNew_York", $"{cultureName}: current request uses invariant coordinates and existing parameters");

            var historicalHandler = new CapturingHandler(_ => Json("{\"hourly\":{\"time\":[\"2024-02-03T06:00\",\"2024-02-03T07:00\",\"2024-02-03T12:00\",\"2024-02-03T17:00\",\"2024-02-03T18:00\",\"bad\"],\"temperature_2m\":[60,70,80,90,100,999]}}"));
            var historical = new OpenMeteoProjectTemperatureService(new HttpClient(historicalHandler));
            var historicalResult = await historical.GetHistoricalDaytimeAverageAsync(Coordinates, TestDate, 7, 17, CancellationToken.None);
            var historicalUri = historicalHandler.Requests.Single();
            CompatibilityChecks.Assert(historicalResult.RoundedTemperatureFahrenheit == 80, $"{cultureName}: inclusive local-hour average remains 80°F");
            CompatibilityChecks.Assert(historicalUri.AbsoluteUri == "https://archive-api.open-meteo.com/v1/archive?latitude=38.2115&longitude=-85.5565&start_date=2024-02-03&end_date=2024-02-03&hourly=temperature_2m&temperature_unit=fahrenheit&timezone=America%2FNew_York", $"{cultureName}: historical request uses Gregorian dates and invariant coordinates");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    private static async Task RunCacheChecksAsync()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            var time = new CultureTestTimeProvider(new DateTimeOffset(2026, 8, 10, 12, 0, 0, TimeSpan.Zero));
            var currentHandler = new CapturingHandler(_ => Json("{\"current\":{\"temperature_2m\":72}}"));
            var current = new OpenMeteoProjectTemperatureService(new HttpClient(currentHandler), time);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            await current.GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar-SA");
            await current.GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
            CompatibilityChecks.Assert(currentHandler.RequestCount == 1, "current cache survives a culture transition");

            var historicalHandler = new CapturingHandler(_ => Json("{\"hourly\":{\"time\":[\"2024-02-03T07:00\"],\"temperature_2m\":[70]}}"));
            var historical = new OpenMeteoProjectTemperatureService(new HttpClient(historicalHandler), time);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
            await historical.GetHistoricalDaytimeAverageAsync(Coordinates, TestDate, 7, 17, CancellationToken.None);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            await historical.GetHistoricalDaytimeAverageAsync(Coordinates, TestDate, 7, 17, CancellationToken.None);
            CompatibilityChecks.Assert(historicalHandler.RequestCount == 1, "historical cache survives a culture transition");

            var distinctHandler = new CapturingHandler(_ => Json("{\"current\":{\"temperature_2m\":70}}"));
            var distinct = new OpenMeteoProjectTemperatureService(new HttpClient(distinctHandler));
            await distinct.GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
            await distinct.GetCurrentTemperatureAsync(new ProjectCoordinates(38.2116, -85.5565, Coordinates.TimeZoneId), CancellationToken.None);
            CompatibilityChecks.Assert(distinctHandler.RequestCount == 2, "current cache retains coordinate precision semantics");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    private static async Task RunFailureChecksAsync()
    {
        var httpFailure = new CapturingHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        var failureResult = await new OpenMeteoProjectTemperatureService(new HttpClient(httpFailure)).GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
        CompatibilityChecks.Assert(!failureResult.IsSuccess, "HTTP failure keeps manual-entry fallback behavior");

        var malformed = new CapturingHandler(_ => Json("not-json"));
        var malformedResult = await new OpenMeteoProjectTemperatureService(new HttpClient(malformed)).GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
        CompatibilityChecks.Assert(!malformedResult.IsSuccess, "malformed JSON keeps manual-entry fallback behavior");

        var missing = new CapturingHandler(_ => Json("{\"current\":{}}"));
        var missingResult = await new OpenMeteoProjectTemperatureService(new HttpClient(missing)).GetCurrentTemperatureAsync(Coordinates, CancellationToken.None);
        CompatibilityChecks.Assert(!missingResult.IsSuccess, "missing current temperature keeps manual-entry fallback behavior");

        var emptyHistorical = new CapturingHandler(_ => Json("{\"hourly\":{\"time\":[\"bad\"],\"temperature_2m\":[70]}}"));
        var emptyResult = await new OpenMeteoProjectTemperatureService(new HttpClient(emptyHistorical)).GetHistoricalDaytimeAverageAsync(Coordinates, TestDate, 7, 17, CancellationToken.None);
        CompatibilityChecks.Assert(!emptyResult.IsSuccess, "no valid historical timestamps keeps manual-entry fallback behavior");

        var cancellation = new CancellationHandler();
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();
        var propagated = false;
        try
        {
            await new OpenMeteoProjectTemperatureService(new HttpClient(cancellation)).GetCurrentTemperatureAsync(Coordinates, cancellationSource.Token);
        }
        catch (OperationCanceledException)
        {
            propagated = true;
        }

        CompatibilityChecks.Assert(propagated, "cancellation remains OperationCanceledException");
    }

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
        public override DateTimeOffset GetUtcNow() => initialUtcNow;
    }
}
