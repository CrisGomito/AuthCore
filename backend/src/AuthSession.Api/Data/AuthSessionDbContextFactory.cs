using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace AuthSession.Api.Data;

public sealed class AuthSessionDbContextFactory : IDesignTimeDbContextFactory<AuthSessionDbContext>
{
    public AuthSessionDbContext CreateDbContext(string[] args)
    {
        var basePath = Directory.GetCurrentDirectory();
        var config = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets<AuthSessionDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = config.GetConnectionString("cn")
            ?? config.GetConnectionString("AuthSessionDbContext")
            ?? throw new InvalidOperationException("No se encontró la cadena de conexión 'cn'.");

        var optionsBuilder = new DbContextOptionsBuilder<AuthSessionDbContext>();
        optionsBuilder.UseSqlServer(connectionString);
        return new AuthSessionDbContext(optionsBuilder.Options);
    }
}
