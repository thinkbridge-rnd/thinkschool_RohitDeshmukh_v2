using System.Net.Http.Headers;
using System.Net.Http.Json;
using Azure.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;

namespace QuotesGateway;

/// <summary>Passes the app's /api calls from the Static Web App on to the Quotes API.</summary>
public class GatewayFunction(TokenCredential identity, IConfiguration settings)
{
    private static readonly HttpClient Api = new();

    [Function("gateway")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", "post", "delete", Route = "{*path}")] HttpRequest request,
        string path,
        CancellationToken ct)
    {
        if (path == "whoami" && request.Method == "GET") return await WhoAmIAsync(ct);

        // Only what the app uses. Nothing else can be reached with the Function's identity.
        // Who may delete or change something is checked by the API: it knows the owner, the gateway does not.
        var allowed = path is "quotes" or "collections"
            || path.StartsWith("quotes/")
            || path.StartsWith("collections/")
            || (request.Method == "POST" && path.StartsWith("auth/"));
        if (!allowed) return new NotFoundResult();

        var url = $"{settings["QuotesApi:BaseUrl"]}/api/{path}{request.QueryString}";
        using var call = new HttpRequestMessage(new HttpMethod(request.Method), url);
        if (request.Method == "POST")
        {
            call.Content = new StreamContent(request.Body);
            call.Content.Headers.TryAddWithoutValidation("Content-Type", request.ContentType);
        }

        var userToken = request.Headers.Authorization.ToString();
        if (userToken.Length > 0)
        {
            // A logged-in user acts as themselves.
            call.Headers.TryAddWithoutValidation("Authorization", userToken);
        }
        else if (request.Method == "GET")
        {
            // Reading without a login: Azure gives the Function a token for its own identity.
            call.Headers.Authorization = await IdentityTokenAsync(ct);
        }

        using var answer = await Api.SendAsync(call, ct);
        if (answer.Headers.TryGetValues("X-Total-Count", out var total))
        {
            request.HttpContext.Response.Headers["X-Total-Count"] = total.First(); // the pager needs it
        }

        var body = await answer.Content.ReadAsStringAsync(ct);
        return new ContentResult
        {
            StatusCode = (int)answer.StatusCode,
            ContentType = answer.Content.Headers.ContentType?.ToString(),
            Content = body.Length > 0 ? body : null, // logout answers 204, which must have no body
        };
    }

    private async Task<AuthenticationHeaderValue> IdentityTokenAsync(CancellationToken ct)
    {
        var scope = new TokenRequestContext([$"{settings["QuotesApi:Audience"]}/.default"]);
        var token = await identity.GetTokenAsync(scope, ct);
        return new AuthenticationHeaderValue("Bearer", token.Token);
    }

    /// <summary>
    /// Proof that the API accepts the Function's token. Reading is open to everyone, so a good list proves nothing:
    /// this tries a write instead. The body is empty, so nothing can be saved. The token is never returned.
    /// </summary>
    private async Task<IActionResult> WhoAmIAsync(CancellationToken ct)
    {
        using var write = new HttpRequestMessage(HttpMethod.Post, $"{settings["QuotesApi:BaseUrl"]}/api/quotes")
        {
            Content = JsonContent.Create(new { }),
        };
        write.Headers.Authorization = await IdentityTokenAsync(ct);
        using var answer = await Api.SendAsync(write, ct);

        return new OkObjectResult(new
        {
            writeWithFunctionToken = (int)answer.StatusCode,
            meaning = "403: the API knows the Function but it may not write. 401: the API rejected its token.",
        });
    }
}
