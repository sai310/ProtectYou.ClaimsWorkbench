namespace ProtectYou.Claims.Domain.Documents;

/// <summary>
/// Document metadata only. The generated storage key is separate from the
/// original filename, so user input is never used as a disk path.
/// </summary>
public sealed class ClaimDocument
{
    public const long MaximumSizeBytes = 10L * 1024 * 1024;

    private ClaimDocument() { }

    public ClaimDocument(
        Guid id,
        Guid claimId,
        string originalFilename,
        string contentType,
        long sizeBytes,
        Guid storageKey,
        DateTimeOffset createdAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A document ID is required.", nameof(id));
        }

        if (claimId == Guid.Empty)
        {
            throw new ArgumentException("A claim ID is required.", nameof(claimId));
        }

        if (string.IsNullOrWhiteSpace(originalFilename))
        {
            throw new ArgumentException("An original filename is required.", nameof(originalFilename));
        }

        if (string.IsNullOrWhiteSpace(contentType))
        {
            throw new ArgumentException("A content type is required.", nameof(contentType));
        }

        if (sizeBytes < 0 || sizeBytes > MaximumSizeBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sizeBytes),
                sizeBytes,
                $"A document must be between 0 and {MaximumSizeBytes} bytes.");
        }

        if (storageKey == Guid.Empty)
        {
            throw new ArgumentException("A generated storage key is required.", nameof(storageKey));
        }

        Id = id;
        ClaimId = claimId;
        OriginalFilename = originalFilename.Trim();
        ContentType = contentType.Trim();
        SizeBytes = sizeBytes;
        StorageKey = storageKey;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid ClaimId { get; private set; }

    public string OriginalFilename { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public long SizeBytes { get; private set; }

    public Guid StorageKey { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
