using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using ModularBackend.Application.Abstractions.Events.Notifications;
using ModularBackend.Application.Abstractions.Persistence;
using ModularBackend.Domain.Abstractions;
using ModularBackend.Domain.Events;
using ModularBackend.Infrastructure.Messaging.Outbox;
using System;
using System.Collections.Generic;
using System.Text;

namespace ModularBackend.Infrastructure.Persistence
{
    public sealed class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly INotificationPublisher _notificationPublisher;
        private IDbContextTransaction? _transaction;
        private List<IDomainEvent> _committedDomainEvents = new();
        private readonly ILogger<UnitOfWork> _logger;

        public bool HasActiveTransaction => _transaction is not null;

        public UnitOfWork(
            ApplicationDbContext dbContext,
            INotificationPublisher notificationPublisher,
            ILogger<UnitOfWork> logger)
        {
            _dbContext = dbContext;
            _notificationPublisher = notificationPublisher;
            _logger = logger;
        }

        public async Task BeginTransactionAsync(CancellationToken ct = default)
        {
            if (_transaction is not null) return;
            _transaction = await _dbContext.Database.BeginTransactionAsync(ct);
        }

        public async Task SaveChangesAsync(CancellationToken ct = default)
        {
            var domainEvents = _dbContext.CollectDomainEvents(deleteDomainsEvents: true).ToList();

            var outboxMessages = DomainEventsToOutboxMessageFactory.Map(domainEvents);

            if (outboxMessages.Count > 0)
                await _dbContext.OutboxMessages.AddRangeAsync(outboxMessages, ct);

            await _dbContext.SaveChangesAsync(ct);

            _committedDomainEvents.AddRange(domainEvents);
        }

        public async Task CommitAsync(CancellationToken ct = default)
        {
            if (_transaction is null)
                throw new InvalidOperationException("No active transaction.");

            await _transaction.CommitAsync(ct);
            await _transaction.DisposeAsync();
            _transaction = null;

            foreach (var domainEvent in _committedDomainEvents)
            {
                try
                {
                    var notification = NotificationsMaps.Map(domainEvent);
                    if (notification is not null)
                        await _notificationPublisher.Publish(notification, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "Post-commit notification failed for domain event {DomainEventType}",
                        domainEvent.Type);
                }
            }

            _committedDomainEvents.Clear();
        }

        public async Task RollbackAsync(CancellationToken ct = default)
        {
            if (_transaction is null) return;

            await _transaction.RollbackAsync(ct);
            await _transaction.DisposeAsync();
            _transaction = null;
            _committedDomainEvents.Clear();
        }
    }
}
