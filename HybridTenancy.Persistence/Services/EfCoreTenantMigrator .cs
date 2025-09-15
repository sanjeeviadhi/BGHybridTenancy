using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using HybridTenancy.Application.Services;
using HybridTenancy.Persistence.DbContexts;
using HybridTenancy.Shared.Enums;
using Microsoft.EntityFrameworkCore.Diagnostics;

public class EfCoreTenantMigrator : ITenantMigrator
{
    private readonly TenantDbContext _sharedDbContext;
    private readonly ILogger<EfCoreTenantMigrator> _logger;

    public EfCoreTenantMigrator(
        TenantDbContext sharedDbContext,
        ILogger<EfCoreTenantMigrator> logger)
    {
        _sharedDbContext = sharedDbContext;
        _logger = logger;
    }

    /// <summary>
    /// Applies migrations conditionally based on tenant type.
    /// </summary>
    public async Task ApplyMigrationsAsync(TenantInfo tenant)
    {
        try
        {
            if (tenant.Mode == TenantMode.Isolated)
            {
                // Blue-Green logic for isolated tenant
                var inactiveSchema = tenant.ActiveSchema == SchemaVersion.Blue ? "green" : "blue";

                _logger.LogInformation(
                    "Preparing migrations for Isolated Tenant {TenantId} on {Schema} schema",
                    tenant.TenantId, inactiveSchema);

                var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
                optionsBuilder.UseNpgsql(tenant.ConnectionString!, opts =>
                {
                    opts.MigrationsAssembly("HybridTenancy.Persistence");
                    opts.MigrationsHistoryTable("__EFMigrationsHistory", schema: inactiveSchema);
                });

                // Suppress EF warning about pending changes (since snapshot uses "blue")
                optionsBuilder.ConfigureWarnings(warnings =>
                    warnings.Ignore(RelationalEventId.PendingModelChangesWarning));

                using var isolatedContext = new ApplicationDbContext(optionsBuilder.Options, inactiveSchema);
                await isolatedContext.Database.MigrateAsync();

                _logger.LogInformation(
                    "✅ Migrations applied to {Schema} schema for Isolated Tenant {TenantId}",
                    inactiveSchema, tenant.TenantId);
            }
            else if (tenant.Mode == TenantMode.Shared)
            {
                // Shared tenant: simple migration on shared DB
                _logger.LogInformation(
                    "Applying migrations for Shared Tenant {TenantId}",
                    tenant.TenantId);

                await _sharedDbContext.Database.MigrateAsync();

                _logger.LogInformation(
                    "✅ Shared DB migrations completed for Tenant {TenantId}",
                    tenant.TenantId);
            }
            else
            {
                _logger.LogWarning(
                    "Unknown tenant mode for Tenant {TenantId}", tenant.TenantId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex, "❌ Migration FAILED for Tenant {TenantId}", tenant.TenantId);
            throw;
        }
    }

    /// <summary>
    /// Switches the active schema for an isolated tenant after migration.
    /// </summary>
    public Task SwitchSchemaAsync(TenantInfo tenant)
    {
        if (tenant.Mode == TenantMode.Isolated)
        {
            tenant.ActiveSchema = tenant.ActiveSchema == SchemaVersion.Blue
                ? SchemaVersion.Green
                : SchemaVersion.Blue;

            _logger.LogInformation(
                "🔄 Isolated Tenant {TenantId} switched to {Schema}",
                tenant.TenantId, tenant.ActiveSchema);

            // TODO: Save tenant.ActiveSchema back to DB
        }

        return Task.CompletedTask;
    }
}
