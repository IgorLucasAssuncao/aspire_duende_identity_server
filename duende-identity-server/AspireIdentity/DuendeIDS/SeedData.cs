using Duende.IdentityModel;
using Duende.IdentityServer.EntityFramework.DbContexts;
using Duende.IdentityServer.EntityFramework.Mappers; // <-- IMPORTANTE: Traz o .ToEntity()
using Duende.IdentityServer.Models; // <-- IMPORTANTE: Traz as classes Client, ApiScope, etc.
using DuendeIDS.Data;
using DuendeIDS.Models; // Supondo que sua classe ApplicationUser esteja aqui
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.ServiceDiscovery;
using Serilog;
using System.Globalization;
using System.Security.Claims;

namespace DuendeIDS;

public class SeedData
{
    public static void EnsureSeedData(WebApplication app)
    {
        using (var scope = app.Services.GetRequiredService<IServiceScopeFactory>().CreateScope())
        {
            var resolver = scope.ServiceProvider.GetRequiredService<ServiceEndpointResolver>();

            var endpoints = resolver.GetEndpointsAsync("https://FrontEnd", CancellationToken.None).Result;
            var frontService = endpoints.Endpoints.First().EndPoint.ToString();

            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var contextConfiguration = scope.ServiceProvider.GetRequiredService<ConfigurationDbContext>();
            var contextOperation = scope.ServiceProvider.GetRequiredService<PersistedGrantDbContext>();

            context.Database.Migrate();
            contextConfiguration.Database.Migrate();
            contextOperation.Database.Migrate();

            // =========================================================
            // 1. SEED DE CONFIGURAÇÃO DO DUENDE (Clients, Scopes, etc.)
            // =========================================================
            SeedIdentityServerConfiguration(contextConfiguration, frontService);

            // =========================================================
            // 2. SEED DE USUÁRIOS (ASP.NET Core Identity)
            // =========================================================
            var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var alice = userMgr.FindByNameAsync("alice").Result;
            if (alice == null)
            {
                alice = new ApplicationUser
                {
                    UserName = "alice",
                    Email = "AliceSmith@example.com",
                    EmailConfirmed = true,
                };
                var result = userMgr.CreateAsync(alice, "Pass123$").Result;
                if (!result.Succeeded)
                {
                    throw new Exception(result.Errors.First().Description);
                }

                result = userMgr.AddClaimsAsync(alice, new Claim[]{
                        new Claim(JwtClaimTypes.Name, "Alice Smith"),
                        new Claim(JwtClaimTypes.GivenName, "Alice"),
                        new Claim(JwtClaimTypes.FamilyName, "Smith"),
                        new Claim(JwtClaimTypes.WebSite, "http://alice.example.com"),
                    }).Result;
                if (!result.Succeeded)
                {
                    throw new Exception(result.Errors.First().Description);
                }
                Log.Debug("alice created");
            }
            else
            {
                Log.Debug("alice already exists");
            }

            var eu = userMgr.FindByNameAsync("igor").Result;
            if (eu == null)
            {
                eu = new ApplicationUser
                {
                    UserName = "igor",
                    Email = "igor@mrv.com.br",
                    EmailConfirmed = true
                };
                var result = userMgr.CreateAsync(eu, "Identity123$").Result;
                if (!result.Succeeded)
                {
                    throw new Exception(result.Errors.First().Description);
                }

                result = userMgr.AddClaimsAsync(eu, new Claim[]{
                        new Claim(JwtClaimTypes.Name, "Igor Lucas"),
                        new Claim(JwtClaimTypes.GivenName, "Igor"),
                        new Claim(JwtClaimTypes.FamilyName, "Ribas"),
                        new Claim(JwtClaimTypes.WebSite, "osh"),
                        //new Claim(JwtClaimTypes.Role, "admin"), //Claim de Role para exemplificar autorização baseada em função
                        new Claim("location", "somewhere")
                    }).Result;
                if (!result.Succeeded)
                {
                    throw new Exception(result.Errors.First().Description);
                }
                Log.Debug("bob created");
            }
            else
            {
                Log.Debug("bob already exists");
            }
        }
    }

    // =========================================================
    // MÉTODO AUXILIAR PARA POPULAR O BANCO DE CONFIGURAÇÃO
    // =========================================================
    private static void SeedIdentityServerConfiguration(ConfigurationDbContext context, string frontService)
    {
        // 1. Inserir IdentityResources (Obrigatório para login de usuários humanos)
        //https://docs.duendesoftware.com/identityserver/fundamentals/resources/identity/
        // Definem grupos de claims
        // São traduzidos pelo Duende na hora de obter os dados do Identity (viram Claims)
        // =====================================================================================
        // IDENTITY RESOURCES: Os "Pacotes de Combos" de Dados do Usuário
        // -------------------------------------------------------------------------------------
        // O Frontend NUNCA pede claims isoladas (ex: "nome" ou "cpf") na requisição de login.
        // Ele pede "Pacotes" (via Scopes). Aqui nós definimos quais pacotes existem.
        // Quando o Duende recebe o pedido de um pacote, ele busca as Claims reais 
        // correspondentes no banco de dados e as injeta dentro do Token JWT (id_token).
        // =====================================================================================
        if (!context.IdentityResources.Any())
        {
            var identityResources = new List<IdentityResource>
            {
                new IdentityResources.OpenId(), // O ID único do usuário
                new IdentityResources.Profile() // Nome, sobrenome, etc.
                // Exemplo customizado futuro: 
                // new IdentityResource("dados_rh", "Dados do RH", new[] { "cpf", "cargo" })
            };
            foreach (var resource in identityResources)
            {
                context.IdentityResources.Add(resource.ToEntity());
            }
            context.SaveChanges();
            Log.Debug("IdentityResources inseridos no banco.");
        }

        //https://docs.duendesoftware.com/identityserver/fundamentals/resources/isolation/
        //Documentação sobre ApiResources (grupos de audiência)

        // 2. Inserir ApiScopes (As permissões que as APIs vão exigir)
        if (!context.ApiScopes.Any())
        {
            var apiScopes = new List<ApiScope>
            {
                new ApiScope("api.leitura", "Permissão para ler dados na API"),
                new ApiScope("api.escrita", "Permissão para alterar dados na API")
            };

            foreach (var resource in apiScopes)
            {
                context.ApiScopes.Add(resource.ToEntity());
            }
            context.SaveChanges();
            Log.Debug("ApiScopes inseridos no banco.");
        }

        // 3. Inserir os Clients (As suas aplicações M2M e Frontend)
        if (!context.Clients.Any())
        {
            var clients = new List<Client>
            {
            // ==========================================
            // CLIENT 1: M2M (Worker / Serviço de Background)
            // ==========================================
            new Client
            {
                ClientId = "m2m.app1",
                ClientName = "Bff",
                AllowedGrantTypes = GrantTypes.ClientCredentials, // Fundamental para M2M (sem usuário)
                ClientSecrets = { new Secret("segredo_app1".Sha256()) }, // Lembra do Hash na senha!
                AllowedScopes = { "api.leitura" }
            },

            // ==========================================
            // CLIENT 2: M2M (Outro microserviço)
            // ==========================================
            new Client
            {
                ClientId = "m2m.app2",
                ClientName = "Microsserviço de Relatórios",
                AllowedGrantTypes = GrantTypes.ClientCredentials,
                ClientSecrets = { new Secret("segredo_app2".Sha256()) },
                AllowedScopes = { "api.leitura", "api.escrita" }
            },

            // ==========================================
            // CLIENT 3: Frontend (Web MVC / Angular / React / Blazor)
            // ==========================================
            new Client
            {
                ClientId = "frontend.web",
                ClientName = "Portal do Usuário",
                AllowedGrantTypes = GrantTypes.Code, // Fundamental para humanos (redireciona para tela de login)
                RequirePkce = true,
                ClientSecrets = { new Secret("segredo_front".Sha256()) }, // Útil se for MVC/BFF. Se for SPA puro (Angular/React direto), pode deixar sem secret dependendo da arquitetura.
                
                // Para onde o Duende pode devolver o usuário após o login?
                // Mude a porta para a porta real da sua aplicação frontend
                //Rotas definida pelo AddOpenIdConnect
                RedirectUris = { $"{frontService}signin-oidc" },
                PostLogoutRedirectUris = { $"{frontService}signout-callback-oidc" },
                
                // Frontend precisa saber QUEM é o usuário (openid, profile) E acessar a API (api.leitura)
                AllowedScopes = { "openid", "profile", "api.leitura" },
                
                // Permite gerar Refresh Tokens para o usuário não precisar digitar senha toda hora
                AllowOfflineAccess = true
            }
        };

            foreach (var client in clients)
            {
                // A mágica acontece aqui: Converte o Model simples para as 
                // tabelas complexas do Entity Framework (Clients, ClientSecrets, ClientScopes)
                context.Clients.Add(client.ToEntity());
            }
            context.SaveChanges();
            Log.Debug("Clients (M2M e Frontend) inseridos no banco.");
        }
    }
}