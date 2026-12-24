using System.Text.Json;
using BuildingBlocks.Contracts;
using Microsoft.Extensions.Logging.Abstractions;
using Tasks.Listener.Consumer.Application.Abstractions;
using Tasks.Listener.Consumer.Application.Events;
using Tasks.Listener.Consumer.Domain.Entities;

namespace Tasks.Listener.Consumer.UnitTests;

/// <summary>
/// Unit tests for consumer listener event deduplication.
/// </summary>
public sealed class EventDedupTests
{
    /// <summary>
    /// Verifies a second ingest of the same event identifier is treated as a duplicate.
    /// </summary>
    [Fact]
    public async Task Ingest_DeduplicatesByEventId()
    {
        var repository = new InMemoryEventRepository();
        var service = new EventIngestService(
            repository,
            new InMemoryUnitOfWork(repository),
            new FixedClock(),
            NullLogger<EventIngestService>.Instance);
        var envelope = CreateEnvelope();

        var first = await service.IngestAsync(envelope, CancellationToken.None);
        var second = await service.IngestAsync(envelope, CancellationToken.None);

        Assert.False(first.Duplicate);
        Assert.True(second.Duplicate);
        Assert.Single(repository.Items);
    }

    private static TaskEventEnvelope CreateEnvelope()
    {
        using var document = JsonDocument.Parse("""{"title":"Dedup"}""");
        return new TaskEventEnvelope(
            Guid.Parse("44444444-4444-4444-4444-444444444444"),
            DateTimeOffset.Parse("2026-01-01T00:00:00Z"),
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            Guid.Parse("55555555-5555-5555-5555-555555555555"),
            Guid.Parse("66666666-6666-6666-6666-666666666666"),
            EventType.TaskCreated,
            document.RootElement.Clone());
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.Parse("2026-01-01T00:00:01Z");
    }

    private sealed class InMemoryUnitOfWork : IUnitOfWork
    {
        private readonly InMemoryEventRepository _repository;

        public InMemoryUnitOfWork(InMemoryEventRepository repository)
        {
            _repository = repository;
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            _repository.Commit();
            return Task.FromResult(1);
        }
    }

    private sealed class InMemoryEventRepository : IStoredEventRepository
    {
        private readonly List<StoredEvent> _pending = [];

        public List<StoredEvent> Items { get; } = [];

        public Task<StoredEvent?> GetByIdAsync(Guid eventId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Items.FirstOrDefault(item => item.Id == eventId));
        }

        public Task<bool> ExistsAsync(Guid eventId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Items.Any(item => item.Id == eventId) || _pending.Any(item => item.Id == eventId));
        }

        public Task AddAsync(StoredEvent storedEvent, CancellationToken cancellationToken)
        {
            _pending.Add(storedEvent);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Guid>> ListDistinctTaskIdsAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<Guid>>(Items.Select(item => item.TaskId).Distinct().ToList());
        }

        public Task<StoredEventPage> ListVisiblePageAsync(VisibleEventPageQuery query, CancellationToken cancellationToken)
        {
            var visible = Items.Where(item => query.TaskIds.Contains(item.TaskId)).ToList();
            return Task.FromResult(new StoredEventPage(visible, visible.Count));
        }

        public void Commit()
        {
            Items.AddRange(_pending);
            _pending.Clear();
        }
    }
}
