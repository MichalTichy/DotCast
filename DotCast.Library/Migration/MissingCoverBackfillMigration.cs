using DotCast.Infrastructure.MetadataManager;
using DotCast.Infrastructure.Persistence.Marten.Migration;
using DotCast.SharedKernel.Models;
using DotCast.Storage.Abstractions;
using Marten;
using Microsoft.Extensions.Logging;

namespace DotCast.Library.Migration;

public sealed class MissingCoverBackfillMigration(IStorage storage, ILogger<MissingCoverBackfillMigration> logger) : IMartenMigration
{
    public int Version => 2026121801;

    public async Task MigrateAsync(IDocumentSession session, CancellationToken ct)
    {
        var books = await session.Query<AudioBook>()
            .Where(book => book.AudioBookInfo.ImageUrl == null || book.AudioBookInfo.ImageUrl == "")
            .ToListAsync(ct);
        var updated = 0;
        foreach (var book in books)
        {
            ct.ThrowIfCancellationRequested();
            var source = storage.GetStorageEntry(book.Id);
            if (source is null || CoverImageSelector.SelectCover(source) is not { } cover) continue;
            book.AudioBookInfo.ImageUrl = cover;
            session.Update(book);
            updated++;
        }
        logger.LogInformation("Restored local covers for {Count} audiobooks without an image.", updated);
    }
}
