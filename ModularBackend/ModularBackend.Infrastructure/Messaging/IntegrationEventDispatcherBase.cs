using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModularBackend.Application.Abstractions.Events.IntegrationEvents;
using ModularBackend.Application.Abstractions.Services.Messaging;
using ModularBackend.Application.Features.Products.CreateProduct;
using System.Text.Json;

namespace ModularBackend.Infrastructure.Messaging
{
    public abstract class IntegrationEventDispatcherBase 
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IProcessedIntegrationEventStore _processedStore;
        private readonly ILogger<IntegrationEventDispatcherBase> _logger;

        // El diccionario mapea el nombre del string al Tipo de la clase C#
        private static readonly Dictionary<string, Type> _eventTypeMapping = new()
        {
            { IntegrationEventNames.ProductCreatedV1, typeof(ProductCreatedIntegrationEvent) },
        };

        public IntegrationEventDispatcherBase(
            IServiceProvider serviceProvider,
            IProcessedIntegrationEventStore processedStore,
            ILogger<IntegrationEventDispatcherBase> logger)
        {
            _serviceProvider = serviceProvider;
            _processedStore = processedStore;
            _logger = logger;
        }

        public async Task DispatchAsync(
            string messageIdRaw,
            string eventType,
            string payload,
            string consumerName,
            CancellationToken cancellationToken)
        {
            if (!Guid.TryParse(messageIdRaw, out var eventId)) return;

            var started = await _processedStore.TryStartProcessingAsync(
                eventId,
                consumerName,
                eventType,
                cancellationToken);

            if (!started)
            {
                return;
            }

            try
            {
                var clrType = ResolveClrEventType(eventType);

                var integrationEvent = JsonSerializer.Deserialize(payload, clrType)
                    ?? throw new InvalidOperationException(
                        $"Payload for '{eventType}' could not be deserialized.");

                await DispatchToHandlersAsync(clrType, integrationEvent, cancellationToken);

                await _processedStore.MarkAsProcessedAsync(
                    eventId,
                    consumerName,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                await _processedStore.MarkAsFailedAsync(
                    eventId,
                    consumerName,
                    ex.Message,
                    cancellationToken);

                _logger.LogError(ex,
                    "Error dispatching integration event {EventId} for consumer {ConsumerName}",
                    eventId,
                    consumerName);

                throw;
            }
        }

        protected abstract Type ResolveClrEventType(string eventType);

        protected abstract Task DispatchToHandlersAsync(
            Type clrType,
            object integrationEvent,
            CancellationToken cancellationToken);
    }
}
