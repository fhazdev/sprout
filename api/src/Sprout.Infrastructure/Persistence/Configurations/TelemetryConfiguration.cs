using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sprout.Domain.Telemetry;

namespace Sprout.Infrastructure.Persistence.Configurations;

internal sealed class TelemetryDayConfiguration : IEntityTypeConfiguration<TelemetryDay>
{
    public void Configure(EntityTypeBuilder<TelemetryDay> builder)
    {
        // Two jobs at once cannot both save the same day.
        builder.HasKey(day => day.Day);
        builder.Property(day => day.AwsSpend).HasPrecision(12, 4);
    }
}

internal sealed class TelemetryTotalConfiguration : IEntityTypeConfiguration<TelemetryTotal>
{
    public void Configure(EntityTypeBuilder<TelemetryTotal> builder)
    {
        // The report always asks for one period and kind over some time, so they come first.
        builder.HasKey(total => new { total.Period, total.Kind, total.StartsAt, total.Name, total.Status, total.Code });
        builder.Property(total => total.Name).HasMaxLength(TelemetryTotal.MaxNameLength);
        builder.Property(total => total.Code).HasMaxLength(TelemetryTotal.MaxCodeLength);
    }
}

internal sealed class TelemetryErrorConfiguration : IEntityTypeConfiguration<TelemetryError>
{
    public void Configure(EntityTypeBuilder<TelemetryError> builder)
    {
        builder.Property(error => error.Endpoint).HasMaxLength(TelemetryTotal.MaxNameLength);
        builder.Property(error => error.Code).HasMaxLength(TelemetryTotal.MaxCodeLength);
        builder.Property(error => error.Exception).HasMaxLength(TelemetryTotal.MaxNameLength);
        builder.Property(error => error.TraceId).HasMaxLength(TelemetryError.MaxIdLength);
        builder.Property(error => error.GatewayRequestId).HasMaxLength(TelemetryError.MaxIdLength);

        builder.HasIndex(error => error.At);
    }
}
