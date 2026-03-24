using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddOpenApi();

builder.Services.AddAuthentication("Bearer")
.AddJwtBearer("Bearer", options =>
{
    options.Authority = "https://localhost:5001";
    options.TokenValidationParameters = new() { ValidateAudience = false };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("PodeLerDados", policy =>
        policy.RequireClaim("scope", "api.leitura"));
});

builder.Services.AddHttpClient("Ids", options =>
{
    options.BaseAddress = new("https+http://Ids");
});

var app = builder.Build();

app.MapGet("/api/dados", async (IHttpClientFactory httpClientFactory) =>
{
    var client = httpClientFactory.CreateClient("Ids");

    var dict = new Dictionary<string, string>
    {
        { "client_id", "m2m.app1" },
        { "client_secret", "segredo_app1" },
        { "grant_type", "client_credentials" },
    };

    var requestBody = new FormUrlEncodedContent(dict);

    var tokenResponse = await client.PostAsync("connect/token", requestBody);

    return Results.Content(await tokenResponse.Content.ReadAsStringAsync(), "application/json");
}).RequireAuthorization("PodeLerDados");

app.Run();

struct Token {

    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; }

}
