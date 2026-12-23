using MeetIQ.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeetIQ.Infrastructure.Persistence.Configurations
{
    public class MeetingSeriesConfiguration : IEntityTypeConfiguration<MeetingSeries>
    {
        public void Configure(EntityTypeBuilder<MeetingSeries> builder)
        {
            builder.HasKey(s => s.Id);

            builder.Property(s => s.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(s => s.OwnerId)
                .IsRequired();

            builder.HasOne(s => s.Owner)
                .WithMany()
                .HasForeignKey(s => s.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(s => s.Members)
                .WithOne(m => m.Series)
                .HasForeignKey(m => m.SeriesId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(s => s.Meetings)
                .WithOne(m => m.Series)
                .HasForeignKey(m => m.SeriesId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasMany(s => s.Invitations)
                .WithOne(i => i.Series)
                .HasForeignKey(i => i.SeriesId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.ToTable("MeetingSeries");
        }
    }
}
