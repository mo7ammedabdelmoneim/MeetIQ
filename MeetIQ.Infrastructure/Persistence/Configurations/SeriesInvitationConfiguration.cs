using MeetIQ.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeetIQ.Infrastructure.Persistence.Configurations
{
    public class SeriesInvitationConfiguration : IEntityTypeConfiguration<SeriesInvitation>
    {
        public void Configure(EntityTypeBuilder<SeriesInvitation> builder)
        {
            builder.HasKey(i => i.Id);

            builder.HasOne(i => i.Series)
                .WithMany(s => s.Invitations)
                .HasForeignKey(i => i.SeriesId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(i => i.InvitedUser)
                .WithMany()
                .HasForeignKey(i => i.InvitedUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(i => i.InvitedBy)
                .WithMany()
                .HasForeignKey(i => i.InvitedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.ToTable("SeriesInvitations");
        }
    }
}
