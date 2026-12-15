using Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<CrewMember> CrewMembers => Set<CrewMember>();
    public DbSet<Duty> Duties => Set<Duty>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<CrewMember>(e =>
        {
            e.Property(x => x.FirstName).HasMaxLength(100);
            e.Property(x => x.LastName).HasMaxLength(100);
            e.Property(x => x.Role).HasMaxLength(50);
        });

        b.Entity<Duty>(e =>
        {
            e.Property(x => x.Type).HasMaxLength(30);
            e.Property(x => x.Reference).HasMaxLength(30);
            e.HasOne(x => x.CrewMember)
             .WithMany(c => c.Duties)
             .HasForeignKey(x => x.CrewMemberId)
             .OnDelete(DeleteBehavior.Cascade);

            // Index pour les requêtes de planning : un membre sur une plage de dates
            e.HasIndex(x => new { x.CrewMemberId, x.StartUtc });
            e.ToTable(t => t.HasCheckConstraint("CK_Duty_EndAfterStart", "\"EndUtc\" > \"StartUtc\""));
        });
    }
}