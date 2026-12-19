using MeetIQ.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeetIQ.Infrastructure.Persistence.Configurations
{
    public class SeriesMemberConfiguration : IEntityTypeConfiguration<SeriesMember>
    {
        public void Configure(EntityTypeBuilder<SeriesMember> builder)
        {
            builder.HasKey(m => new { m.SeriesId, m.UserId });

            builder.HasOne(m => m.Series)
                .WithMany(s => s.Members)
                .HasForeignKey(m => m.SeriesId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(m => m.User)
                .WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.ToTable("SeriesMembers");
        }
    }
}
