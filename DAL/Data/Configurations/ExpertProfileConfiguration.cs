using DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Data.Configurations;

/// <summary>
/// Defines the Entity Framework Core mapping and persistence constraints for the expert Profile  entity.
/// </summary>
public class ExpertProfileConfiguration : IEntityTypeConfiguration<ExpertProfile>
{
    /// <summary>
    /// Configures the required application operation for expert Profile Configuration.
    /// </summary>
    public void Configure(EntityTypeBuilder<ExpertProfile> builder)
    {
        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.UserId).IsUnique();
        builder.Property(x => x.ConsultationPrice).HasPrecision(18, 2);
        builder.ToTable(t =>
            t.HasCheckConstraint("CK_ExpertProfile_Price", "[ConsultationPrice] >= 0")
        );
    }
}
