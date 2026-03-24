using DuendeIDS.DataAccess.Models;
using DuendeIDS.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DuendeIDS.Data;

//IdentityDbContext is a DbContext that includes all the tables for ASP.NET Identity
public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("identity");
       base.OnModelCreating(modelBuilder);
    }
}
