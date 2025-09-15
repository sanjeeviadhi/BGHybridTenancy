using System.Data;
using HybridTenancy.Persistence.DbContexts;
using HybridTenancy.Shared.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HybridTenancy.Service.Multitenancy
{
    public class TenantConnectionFactory
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<TenantConnectionFactory> _logger;

        public TenantConnectionFactory(IHttpContextAccessor httpContextAccessor, ILogger<TenantConnectionFactory> logger)
        {
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        public IDbConnection CreateConnection()
        {
            var tenant = (TenantInfo)_httpContextAccessor.HttpContext!.Items["TenantInfo"]!;
            var conn = new NpgsqlConnection(tenant.ConnectionString);
            conn.Open();
            return conn;
        }

        public DbContext CreateDbContext()
        {
            var tenant = (TenantInfo)_httpContextAccessor.HttpContext!.Items["TenantInfo"]!;
            var schemaName = tenant.ActiveSchema == SchemaVersion.Blue ? "blue" : "green";

            if (tenant.Mode == TenantMode.Isolated)
            {
                var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
                optionsBuilder.UseNpgsql(tenant.ConnectionString!, npgsql =>
                {
                    npgsql.MigrationsHistoryTable("__EFMigrationsHistory", schemaName);
                });
                return new ApplicationDbContext(optionsBuilder.Options, schemaName);
            }
            else
            {
                var optionsBuilder = new DbContextOptionsBuilder<TenantDbContext>();
                optionsBuilder.UseNpgsql(tenant.ConnectionString!, npgsql =>
                {
                    npgsql.MigrationsHistoryTable("__EFMigrationsHistory", schemaName);
                });
                return new TenantDbContext(optionsBuilder.Options, schemaName);
            }
        }
    }
}
