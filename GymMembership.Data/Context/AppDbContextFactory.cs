using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace GymMembership.Data.Context
{
    /// <summary>
    /// Creates <see cref="AppDbContext"/> for EF Core tooling (migrations add/remove/script,
    /// database update) without building the API's web host.
    /// The connection string is read from the API's appsettings files, or from the
    /// <c>ConnectionStrings__DefaultConnection</c> environment variable, which takes precedence.
    /// </summary>
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        private const string ConnectionName = "DefaultConnection";

        public AppDbContext CreateDbContext(string[] args)
        {
            string environment =
                Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                ?? "Development";

            IConfiguration configuration = new ConfigurationBuilder()
                .SetBasePath(FindSettingsDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile($"appsettings.{environment}.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            string connectionString = configuration.GetConnectionString(ConnectionName)
                ?? throw new InvalidOperationException(
                    $"Connection string '{ConnectionName}' not found. Run the EF tools with " +
                    "'-s GymMembership.API', or set the ConnectionStrings__DefaultConnection environment variable.");

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(connectionString)
                .Options;

            return new AppDbContext(options);
        }

        /// <summary>
        /// The EF tools run from the startup project's directory. Use it when it holds
        /// appsettings.json (startup = API); otherwise look for the sibling or child API project.
        /// </summary>
        private static string FindSettingsDirectory()
        {
            string current = Directory.GetCurrentDirectory();
            string[] candidates =
            {
                current,
                Path.Combine(current, "..", "GymMembership.API"),
                Path.Combine(current, "GymMembership.API")
            };

            foreach (string candidate in candidates)
            {
                if (File.Exists(Path.Combine(candidate, "appsettings.json")))
                    return Path.GetFullPath(candidate);
            }

            return current;
        }
    }
}
