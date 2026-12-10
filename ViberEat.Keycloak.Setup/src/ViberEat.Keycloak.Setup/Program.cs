using ViberEat.Keycloak.Setup;

// Local Aspire job only. Credentials are secret parameters, never command-line arguments.
if (args.Length != 1)
{
    Console.Error.WriteLine("Expected one rendered realm JSON file.");
    return 2;
}
try
{
    static string Required(string key) => Environment.GetEnvironmentVariable(key) is { Length: > 0 } value
        ? value : throw new InvalidOperationException($"Missing {key}.");
    using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
    using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
    {
        BaseAddress = RealmInstaller.LoopbackOrigin(Required("SETUP_ORIGIN")), Timeout = TimeSpan.FromSeconds(30)
    };
    await new RealmInstaller(http).ApplyAsync(await File.ReadAllTextAsync(args[0], deadline.Token),
        Required("SETUP_CLIENT_ID"), Required("SETUP_CLIENT_SECRET"), deadline.Token);
    Console.WriteLine("Realm configuration verified; dependents may start.");
    return 0;
}
catch (Exception error) when (error is HttpRequestException or InvalidOperationException or InvalidDataException
    or IOException or OperationCanceledException or System.Text.Json.JsonException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(error.Message); // Never print credentials, tokens or Admin REST response bodies.
    return 1;
}
