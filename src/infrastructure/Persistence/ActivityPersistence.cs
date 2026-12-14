using Microsoft.EntityFrameworkCore;
using ScienceActivityAgent.Application.Ports;
using ScienceActivityAgent.Domain.Models;
using ScienceActivityAgent.Domain.Validation;
using System.Text.Json;

namespace ScienceActivityAgent.Infrastructure.Persistence;

public sealed class ActivityEntity
{
    public string ActivityId { get; set; } = "";

    public string? ParentActivityId { get; set; }

    public int Version { get; set; }

    public string Operation { get; set; } = "";

    public string Topic { get; set; } = "";

    public int Age { get; set; }

    public int Participants { get; set; }

    public int DurationMinutes { get; set; }

    public string? Constraints { get; set; }

    public string ScientificDepth { get; set; } = "";

    public string ExperimentId { get; set; } = "";

    public string ResultJson { get; set; } = "";

    public string ValidationJson { get; set; } = "";

    public string ExecutionId { get; set; } = "";

    public string? TraceId { get; set; }

    public int DurationMs { get; set; }

    public string Status { get; set; } = "";

    public DateTimeOffset CreatedAtUtc { get; set; }
}

public sealed class ActivityDbContext(DbContextOptions<ActivityDbContext> options) : DbContext(options)
{
    public DbSet<ActivityEntity> Activities => Set<ActivityEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ActivityEntity>(entity =>
        {
            entity.HasKey(e => e.ActivityId);
            entity.HasIndex(e => e.ParentActivityId);
            entity.HasIndex(e => e.ExecutionId);
            entity.Property(e => e.ResultJson).IsRequired();
        });
    }
}

public sealed class SqliteActivityRepository(ActivityDbContext db) : IActivityRepository
{
    public async Task SaveAsync(StoredActivity activity, CancellationToken cancellationToken)
    {
        db.Activities.Add(new ActivityEntity
        {
            ActivityId = activity.ActivityId,
            ParentActivityId = activity.ParentActivityId,
            Version = activity.Version,
            Operation = activity.Operation,
            Topic = activity.Topic,
            Age = activity.Age,
            Participants = activity.Participants,
            DurationMinutes = activity.DurationMinutes,
            Constraints = activity.Constraints,
            ScientificDepth = activity.ScientificDepth,
            ExperimentId = activity.ExperimentId,
            ResultJson = JsonSerializer.Serialize(activity.Plan, CatalogJson.Options),
            ValidationJson = JsonSerializer.Serialize(activity.Validation, CatalogJson.Options),
            ExecutionId = activity.ExecutionId,
            TraceId = activity.TraceId,
            DurationMs = activity.DurationMs,
            Status = activity.Status,
            CreatedAtUtc = activity.CreatedAtUtc,
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<StoredActivity?> GetAsync(string activityId, CancellationToken cancellationToken)
    {
        var entity = await db.Activities.AsNoTracking().FirstOrDefaultAsync(a => a.ActivityId == activityId, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        var plan = JsonSerializer.Deserialize<ActivityPlan>(entity.ResultJson, CatalogJson.Options)
            ?? throw new InvalidDataException($"La actividad {activityId} tiene un resultado vacío.");

        return new StoredActivity(
            entity.ActivityId,
            entity.ParentActivityId,
            entity.Version,
            entity.Operation,
            entity.Topic,
            entity.Age,
            entity.Participants,
            entity.DurationMinutes,
            entity.Constraints,
            entity.ScientificDepth,
            entity.ExperimentId,
            plan,
            entity.ExecutionId,
            entity.TraceId,
            entity.DurationMs,
            entity.Status,
            entity.CreatedAtUtc,
            JsonSerializer.Deserialize<ValidationResult>(entity.ValidationJson, CatalogJson.Options)
                ?? throw new InvalidDataException($"La actividad {activityId} no tiene validación guardada."));
    }
}
