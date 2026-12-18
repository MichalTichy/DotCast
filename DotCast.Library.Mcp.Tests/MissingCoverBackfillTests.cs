using DotCast.Infrastructure.CurrentTenancyProvider;
using DotCast.Library.Migration;
using DotCast.SharedKernel.Models;
using DotCast.Storage.Abstractions;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace DotCast.Library.Mcp.Tests;

public sealed class MissingCoverBackfillTests(McpHostFixture fixture) : IClassFixture<McpHostFixture>
{
    [Fact]
    public async Task Backfill_restores_local_covers_without_changing_other_metadata_or_existing_covers()
    {
        var coverPath = Path.Combine(Path.GetTempPath(), $"dotcast-cover-{Guid.NewGuid():N}.png");
        try
        {
            await File.WriteAllBytesAsync(coverPath, [1]);
            var missing = MetadataPatchTests.Book("missing-cover", "own");
            var existing = MetadataPatchTests.Book("existing-cover", "own");
            existing.AudioBookInfo.ImageUrl = "https://provider.test/cover.jpg";
            var store = fixture.App.Services.GetRequiredService<IDocumentStore>();
            await using (var session = store.LightweightSession(CurrentTenancyProviderNoTenancy.NoTenancyName))
            {
                session.Store(missing, existing);
                await session.SaveChangesAsync();
            }
            var storage = new Mock<IStorage>();
            storage.Setup(s => s.GetStorageEntry(missing.Id)).Returns(new StorageEntryWithFiles(missing.Id, [new(coverPath, "/local/cover.png")], null));
            var migration = new MissingCoverBackfillMigration(storage.Object, NullLogger<MissingCoverBackfillMigration>.Instance);
            await using (var session = store.LightweightSession(CurrentTenancyProviderNoTenancy.NoTenancyName))
            {
                await migration.MigrateAsync(session, default);
                await session.SaveChangesAsync();
            }
            await using var verify = store.QuerySession(CurrentTenancyProviderNoTenancy.NoTenancyName);
            var restored = (await verify.LoadAsync<AudioBook>(missing.Id))!;
            Assert.Equal("/local/cover.png", restored.AudioBookInfo.ImageUrl);
            Assert.Equal("Title", restored.AudioBookInfo.Name);
            Assert.Equal("Description", restored.AudioBookInfo.Description);
            Assert.Single(restored.AudioBookInfo.Chapters);
            Assert.Equal("https://provider.test/cover.jpg", (await verify.LoadAsync<AudioBook>(existing.Id))!.AudioBookInfo.ImageUrl);
            storage.Verify(s => s.UpdateMetadataAsync(It.IsAny<AudioBookInfo>(), It.IsAny<CancellationToken>()), Times.Never);
        }
        finally { File.Delete(coverPath); }
    }
}
