#:project ../ViberEat.Keycloak.Configuration/src/ViberEat.Keycloak.Configuration/ViberEat.Keycloak.Configuration.csproj
#:property PublishAot=false

using System.Text.Json;
using ViberEat.Keycloak.Configuration;

var inputs = args.Where(argument => argument != "--local").ToArray();
var localOptions = args.Length - inputs.Length;
if (inputs.Length != 2 || localOptions > 1 ||
    inputs.Any(argument => argument.StartsWith("--", StringComparison.Ordinal)))
{
    Console.Error.WriteLine("Usage: dotnet run eng/render-realms.cs [--local] <settings.json> <new-output-directory>");
    return 2;
}

try
{
    using var settings = File.OpenRead(inputs[0]);
    RealmRenderer.Render(settings, inputs[1], local: localOptions == 1);
    return 0;
}
catch (Exception error) when (error is JsonException or InvalidDataException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}
