using MeetIQ.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeetIQ.Infrastructure.Persistence.Configurations
{
    public class TaskReleaseRequestConfiguration : IEntityTypeConfiguration<TaskReleaseRequest>
    {
        public void Configure(EntityTypeBuilder<TaskReleaseRequest> builder)
        {
            builder.HasKey(r => r.Id);

            builder.HasOne(r => r.Task)
                .WithMany()
                .HasForeignKey(r => r.TaskId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(r => r.RequestedBy)
                .WithMany()
                .HasForeignKey(r => r.RequestedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(r => r.Approver)
                .WithMany()
                .HasForeignKey(r => r.ApproverUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(r => r.RespondedBy)
                .WithMany()
                .HasForeignKey(r => r.RespondedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(r => new { r.TaskId, r.Status });

            builder.HasIndex(r => r.TaskId)
                .IsUnique()
                .HasFilter("[Status] = 0")
                .HasDatabaseName("IX_TaskReleaseRequests_TaskId_Pending");

            builder.ToTable("TaskReleaseRequests");
        }
    }
}
