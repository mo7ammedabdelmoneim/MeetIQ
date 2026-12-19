using MediatR;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Domain.Entities;

namespace MeetIQ.Application.Features.Series.Commands.CreateSeriesCommand
{
    public class CreateSeriesCommandHandler : IRequestHandler<CreateSeriesCommand, Guid>
    {
        private readonly ISeriesRepository seriesRepository;
        private readonly IUserRepository userRepository;

        public CreateSeriesCommandHandler(
            ISeriesRepository seriesRepository,
            IUserRepository userRepository)
        {
            this.seriesRepository = seriesRepository;
            this.userRepository = userRepository;
        }

        public async Task<Guid> Handle(CreateSeriesCommand request, CancellationToken cancellationToken)
        {
            var owner = await userRepository.GetAsync(u => u.Id == request.RequesterId);
            if (owner == null)
                throw new NotFoundException("User not found");

            var now = DateTime.UtcNow;
            var series = new MeetingSeries
            {
                Id = Guid.NewGuid(),
                Name = request.Name.Trim(),
                OwnerId = request.RequesterId,
                CreatedAt = now
            };

            var ownerMember = new SeriesMember
            {
                SeriesId = series.Id,
                UserId = request.RequesterId,
                JoinedAt = now
            };

            await seriesRepository.AddAsync(series);
            await seriesRepository.AddMemberAsync(ownerMember);
            await seriesRepository.SaveChangesAsync();

            return series.Id;
        }
    }
}
