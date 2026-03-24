using System.Globalization;
using System.Text;
using Duende.IdentityServer.Licensing;
using DuendeIDS;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

var app = builder
    .AddServiceDefaults()
    .ConfigureLogging()
    .ConfigureServices()
    .ConfigurePipeline();

//this seeding is only for the template to bootstrap the DB and users.
// in production you will likely want a different approach.

SeedData.EnsureSeedData(app);


app.Run();


