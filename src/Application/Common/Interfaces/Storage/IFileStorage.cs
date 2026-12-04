using LanguageExt;

namespace Application.Common.Interfaces.Storage;

public interface IFileStorage
{
    public Task SaveAsync(
        string path,
        Stream content,
        string contentType,
        CancellationToken cancellationToken);
    public Task<Option<Stream>> OpenReadAsync(string path, CancellationToken cancellationToken);
    public Task<bool> DeleteAsync(string path, CancellationToken cancellationToken);
    public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken);
}