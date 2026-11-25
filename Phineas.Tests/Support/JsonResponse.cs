using System.Text.Json;

namespace Phineas.Tests.Support;

internal static class JsonResponse
{
    public static async Task<JsonDocument> ReadAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());
}
