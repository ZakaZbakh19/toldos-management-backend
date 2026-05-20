using System;
using System.Collections.Generic;
using System.Text;

namespace ModularBackend.Application.Abstractions.Events.IntegrationEvents
{
    public interface IProductsQueueHandler<in TEvent>
        where TEvent : IIntegrationEvent
    {
        Task HandleAsync(TEvent integrationEvent, CancellationToken ct);
    }
}
