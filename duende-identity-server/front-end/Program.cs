using Microsoft.AspNetCore.Authentication;
using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddControllersWithViews();

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = "Cookies";
    options.DefaultChallengeScheme = "oidc";
})
.AddCookie("Cookies")
.AddOpenIdConnect("oidc", options =>
{
    //options.CallbackPath = "/retorno-do-login"; // Muda a rota fantasma

    // URL onde o Duende IdentityServer está rodando
    options.Authority = "https://localhost:5001";

    // Credenciais cadastradas no Seed do Duende
    options.ClientId = "frontend.web";
    options.ClientSecret = "segredo_front";
    options.ResponseType = "code";

    // Escopos solicitados
    //A aplicação precisa ter eles configurados nos Allowed Scopes
    options.Scope.Add("openid");
    options.Scope.Add("profile");
    options.Scope.Add("api.leitura");

    // Salva o token no cookie para uso posterior
    options.SaveTokens = true;
    options.GetClaimsFromUserInfoEndpoint = true;

    //options.ClaimActions.Clear();
});


builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<AuthTokenHandler>();
builder.Services.AddHttpClient("MeuBff", client =>
{
    client.BaseAddress = new Uri("https+http://bff");
})
.AddHttpMessageHandler<AuthTokenHandler>(); 


var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
name: "default",
pattern: "{controller=Home}/{action=Index}/{id?}")
.WithStaticAssets();

app.Run();

public class AuthTokenHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuthTokenHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var context = _httpContextAccessor.HttpContext;

        if (context != null)
        {
            var token = await context.GetTokenAsync("access_token");

            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        return await base.SendAsync(request, cancellationToken);
    }
}