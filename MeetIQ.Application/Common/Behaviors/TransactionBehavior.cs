using MediatR;
using MeetIQ.Application.Interfaces;
using MeetIQ.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace MeetIQ.Application.Common.Behaviors
{
    public class TransactionBehavior<TRequest, TResponse>
     : IPipelineBehavior<TRequest, TResponse>
    {
        private readonly IUnitOfWork _uow;
        private readonly ILiveUpdateService _liveUpdateService;
        private readonly ILogger<TransactionBehavior<TRequest, TResponse>> _logger;

        public TransactionBehavior(
            IUnitOfWork uow,
            ILiveUpdateService liveUpdateService,
            ILogger<TransactionBehavior<TRequest, TResponse>> logger)
        {
            _uow = uow;
            _liveUpdateService = liveUpdateService;
            _logger = logger;
        }

        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            if (request is not ICommand<TResponse>)
            {
                var nonTxResponse = await next();
                await TryFlushLiveUpdatesAsync(cancellationToken);
                return nonTxResponse;
            }

            TResponse response;
            await _uow.BeginTransactionAsync();

            try
            {
                response = await next();
                await _uow.CommitAsync();
            }
            catch
            {
                _liveUpdateService.Clear();
                await _uow.RollbackAsync();
                throw;
            }

            await TryFlushLiveUpdatesAsync(cancellationToken);
            return response;
        }

        private async Task TryFlushLiveUpdatesAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _liveUpdateService.FlushAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to flush live updates for {RequestType}", typeof(TRequest).Name);
            }
        }
    }
}
