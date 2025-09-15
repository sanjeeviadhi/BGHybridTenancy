using HybridTenancy.Application.Services;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class MigrationController : ControllerBase
{
    private readonly ITenantService _tenantService;
    private readonly ITenantMigrator _migrator;

    public MigrationController(ITenantService tenantService, ITenantMigrator migrator)
    {
        _tenantService = tenantService;
        _migrator = migrator;
    }

    [HttpPost("{tenantId}/migrate")]
    public async Task<IActionResult> ApplyMigrations(Guid tenantId)
    {
        var tenant = await _tenantService.GetTenantAsync(tenantId);
        if (tenant == null) return NotFound();

        await _migrator.ApplyMigrationsAsync(tenant);
        return Ok($"Migrations applied to inactive schema for tenant {tenantId}");
    }

    [HttpPost("{tenantId}/switch")]
    public async Task<IActionResult> SwitchSchema(Guid tenantId)
    {
        var tenant = await _tenantService.GetTenantAsync(tenantId);
        if (tenant == null) return NotFound();

        await _migrator.SwitchSchemaAsync(tenant);
        return Ok($"Tenant {tenantId} is now on {tenant.ActiveSchema} schema");
    }
}
