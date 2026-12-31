using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModularBackend.Application.Abstractions.Events.IntegrationEvents;
using ModularBackend.Application.Abstractions.Services.Messaging;
using ModularBackend.Application.Features.Products.CreateProduct;

namespace ModularBackend.Infrastructure.Messaging
{
    public sealed class IntegrationEventDispatcher : IntegrationEventDispatcherBase, IIntegrationEventDispatcher
    {
        private static readonly Dictionary<string, Type> EventTypes = new()
        {
            { IntegrationEventNames.ProductCreatedV1, typeof(ProductCreatedIntegrationEvent) },
        };

        private readonly IServiceProvider _serviceProvider;

        public IntegrationEventDispatcher(
            IServiceProvider serviceProvider,
            IProcessedIntegrationEventStore processedStore,
            ILogger<IntegrationEventDispatcherBase> logger)
            : base(serviceProvider, processedStore, logger)
        {
            _serviceProvider = serviceProvider;
        }

        protected override Type ResolveClrEventType(string eventType)
            => EventTypes.TryGetValue(eventType, out var type)
                ? type
                : throw new InvalidOperationException($"Unknown integration event type '{eventType}'.");

        protected override Task DispatchToHandlersAsync(
            Type clrType,
            object integrationEvent,
            CancellationToken cancellationToken)
        {
            var handlerType = typeof(IIntegrationEventHandler<>).MakeGenericType(clrType);
            var handler = _serviceProvider.GetRequiredService(handlerType);
            var method = handlerType.GetMethod("HandleAsync")!;

            return (Task)method.Invoke(handler, [integrationEvent, cancellationToken])!;
        }
    }
}
