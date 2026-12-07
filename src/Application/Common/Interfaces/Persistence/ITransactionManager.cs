namespace Application.Common.Interfaces.Persistence;

public interface ITransactionManager
{
    Task<ITransactionScope> BeginTransactionAsync(
        CancellationToken cancellationToken);
}

public interface ITransactionScope : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);

    Task RollbackAsync(CancellationToken cancellationToken);
}
