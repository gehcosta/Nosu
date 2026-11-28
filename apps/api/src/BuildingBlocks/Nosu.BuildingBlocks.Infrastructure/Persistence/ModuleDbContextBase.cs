using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.BuildingBlocks.Infrastructure.Outbox;
using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Infrastructure.Persistence;

public abstract class ModuleDbContextBase(
    DbContextOptions options,
    IHouseholdContext householdContext)
    : DbContext(options), IUnitOfWork
{
    protected abstract string Schema { get; }

    protected HouseholdId? CurrentHouseholdId => householdContext.HouseholdId;

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<OutboxMessage>(builder =>
        {
            builder.ToTable("outbox_messages");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Type).HasMaxLength(500).IsRequired();
            builder.Property(x => x.Content).IsRequired();
            builder.HasIndex(x => x.ProcessedOnUtc);
        });

        ApplyGlobalFilters(modelBuilder);
    }

    private void ApplyGlobalFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var clrType = entityType.ClrType;
            var isHouseholdScoped = typeof(IHouseholdScoped).IsAssignableFrom(clrType);
            var isSoftDeletable = typeof(ISoftDeletable).IsAssignableFrom(clrType);

            if (!isHouseholdScoped && !isSoftDeletable)
            {
                continue;
            }

            var parameter = Expression.Parameter(clrType, "e");
            Expression? combined = null;

            if (isHouseholdScoped)
            {
                var entityHousehold = Expression.Property(parameter, nameof(IHouseholdScoped.HouseholdId));
                var contextProperty = Expression.Property(
                    Expression.Constant(this),
                    nameof(CurrentHouseholdId));
                var nullableEntityHousehold = Expression.Convert(
                    entityHousehold,
                    typeof(HouseholdId?));
                combined = Expression.Equal(nullableEntityHousehold, contextProperty);
            }

            if (isSoftDeletable)
            {
                var deletedAt = Expression.Property(parameter, nameof(ISoftDeletable.DeletedAtUtc));
                var notDeleted = Expression.Equal(
                    deletedAt,
                    Expression.Constant(null, typeof(DateTimeOffset?)));
                combined = combined is null ? notDeleted : Expression.AndAlso(combined, notDeleted);
            }

            if (combined is not null)
            {
                modelBuilder.Entity(clrType).HasQueryFilter(Expression.Lambda(combined, parameter));
            }
        }
    }
}
