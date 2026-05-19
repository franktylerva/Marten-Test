
using JasperFx;
using JasperFx.Events.Daemon;
using Marten;
using Marten.Schema;
using Marten.Storage;
using Microsoft.AspNetCore.Builder;

var builder = WebApplication.CreateBuilder(args);

var connectionString = "Server=localhost;Port=5432;Database=test;User Id=test;Password=test;";

builder.Services.AddMarten(options =>
{
    // Connection
    options.DatabaseSchemaName = "test";
    options.DisableNpgsqlLogging = true;
    options.CommandTimeout = 600;  // 10 minutes
    options.Connection(connectionString);
    options.Advanced.DefaultTenantUsageEnabled = false;
    
    // Schema
    options.Schema.For<Part>().UseOptimisticConcurrency(true);  // Setting to false works
    
    // Multi-Tenancy (This has no impact)
    options.Events.TenancyStyle = TenancyStyle.Conjoined;
    
    // Add Partitioning for each region
    options.Policies.AllDocumentsAreMultiTenantedWithPartitioning(policy =>
    {
        var partitions = policy.ByList();
        partitions.AddPartition("Region1", "Region1");
        partitions.AddPartition("Region2", "Region2");
    });
})
.InitializeWith(new InitialDatabase())
.UseLightweightSessions()
.AddAsyncDaemon(DaemonMode.Solo);

var app = builder.Build();

app.Run();


public class InitialDatabase : IInitialData
{
    public async Task Populate(IDocumentStore store, CancellationToken cancellation)
    {
        await store.Storage.ApplyAllConfiguredChangesToDatabaseAsync(AutoCreate.All);
    }
}

public class Part
{
    public Guid Id { get; set; }
    
    public required string PartNumber { get; set; }
    
    public required string Cage { get; set; }
    
    public required string Description { get; set; }
    
}