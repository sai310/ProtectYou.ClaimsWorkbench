using ProtectYou.Claims.Application.Abstractions;
using ProtectYou.Claims.Application.Contracts;
using ProtectYou.Claims.Domain.Documents;

namespace ProtectYou.Claims.Infrastructure.Documents;

public sealed class LocalClaimDocumentStorage(string rootPath) : IClaimDocumentStorage
{
    private readonly string _rootPath = Path.GetFullPath(rootPath);

    public async Task WriteAsync(Guid storageKey, Stream content, long expectedSizeBytes, CancellationToken cancellationToken)
    {
        if (storageKey == Guid.Empty) throw new ApplicationValidationException("A storage key is required.");
        ArgumentNullException.ThrowIfNull(content);
        if (expectedSizeBytes < 0 || expectedSizeBytes > ClaimDocument.MaximumSizeBytes)
            throw new ApplicationPayloadTooLargeException($"A document must not exceed {ClaimDocument.MaximumSizeBytes} bytes.");

        Directory.CreateDirectory(_rootPath);
        var path = GetPath(storageKey);
        long copied = 0;
        try
        {
            await using var destination = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
            var buffer = new byte[81920];
            while (true)
            {
                var read = await content.ReadAsync(buffer, cancellationToken);
                if (read == 0) break;
                copied += read;
                if (copied > ClaimDocument.MaximumSizeBytes)
                    throw new ApplicationPayloadTooLargeException("The document content exceeds the 10 MiB limit.");
                if (copied > expectedSizeBytes)
                    throw new ApplicationValidationException("The document content exceeds its declared size.");
                await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
            if (copied != expectedSizeBytes)
                throw new ApplicationValidationException("The document content length does not match the declared size.");
        }
        catch
        {
            if (File.Exists(path)) File.Delete(path);
            throw;
        }
    }

    public Task<Stream?> OpenReadAsync(Guid storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (storageKey == Guid.Empty) throw new ApplicationValidationException("A storage key is required.");
        var path = GetPath(storageKey);
        Stream? result = File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true) : null;
        return Task.FromResult(result);
    }

    public Task DeleteAsync(Guid storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (storageKey == Guid.Empty) return Task.CompletedTask;
        var path = GetPath(storageKey);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    private string GetPath(Guid storageKey) => Path.Combine(_rootPath, $"{storageKey:N}.bin");
}
