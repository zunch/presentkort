using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Presentkort.Shared.Persistence;

/// <summary>
/// One database transaction over a connection shared by every module's DbContext in the same scope (ADR-001).
/// Changes made inside <see cref="RunAsync{T}"/> through several modules' persistence commit or roll back
/// together. A call made inside a running unit of work joins the outer transaction.
/// </summary>
public sealed class UnitOfWork : IAsyncDisposable
{
    private readonly List<DbContext> _participants = [];
    private NpgsqlTransaction? _transaction;

    public UnitOfWork(NpgsqlDataSource dataSource)
    {
        Connection = dataSource.CreateConnection();
    }

    public NpgsqlConnection Connection { get; }

    public Task RunAsync(Func<CancellationToken, Task> work, CancellationToken ct = default) =>
        RunAsync(async t =>
        {
            await work(t);
            return true;
        }, ct);

    public async Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken ct = default)
    {
        if (_transaction is not null)
        {
            return await work(ct);
        }

        if (Connection.State != System.Data.ConnectionState.Open)
        {
            await Connection.OpenAsync(ct);
        }

        _transaction = await Connection.BeginTransactionAsync(ct);
        foreach (var participant in _participants)
        {
            await participant.Database.UseTransactionAsync(_transaction, ct);
        }

        try
        {
            var result = await work(ct);
            await _transaction.CommitAsync(ct);
            return result;
        }
        catch
        {
            await _transaction.RollbackAsync(CancellationToken.None);
            foreach (var participant in _participants)
            {
                participant.ChangeTracker.Clear();
            }

            throw;
        }
        finally
        {
            foreach (var participant in _participants)
            {
                await participant.Database.UseTransactionAsync(null, CancellationToken.None);
            }

            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    internal void Enlist(DbContext participant)
    {
        _participants.Add(participant);
        if (_transaction is not null)
        {
            participant.Database.UseTransaction(_transaction);
        }
    }

    public ValueTask DisposeAsync() => Connection.DisposeAsync();
}
