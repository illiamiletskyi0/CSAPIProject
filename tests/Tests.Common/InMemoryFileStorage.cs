using System.Collections.Concurrent;
using Application.Common.Interfaces.Storage;
using LanguageExt;

namespace Tests.Common;

public class InMemoryFileStorage : IFileStorage
{
    private readonly ConcurrentDictionary<string, byte[]> _files = new();

    public IReadOnlyDictionary<string, byte[]> Files => _files;

    public async Task SaveAsync(
        string path,
        Stream content,
        string contentType,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        _files[path] = buffer.ToArray();
    }

    public Task<Option<Stream>> OpenReadAsync(
        string path,
        CancellationToken cancellationToken)
    {
        if (!_files.TryGetValue(path, out var content))
        {
            return Task.FromResult(Option<Stream>.None);
        }

        return Task.FromResult<Option<Stream>>(
            Option<Stream>.Some(new MemoryStream(content, writable: false)));
    }

    public Task<bool> DeleteAsync(
        string path,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(_files.TryRemove(path, out _));
    }

    public Task<bool> ExistsAsync(
        string path,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(_files.ContainsKey(path));
    }
}
