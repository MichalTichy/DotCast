using DotCast.Infrastructure.AppUser;
using DotCast.Infrastructure.CurrentUserProvider;
using DotCast.Infrastructure.Persistence.Repositories;
using DotCast.Library.Handlers;
using DotCast.SharedKernel.Models;
using Moq;
using Xunit;

namespace DotCast.Library.Mcp.Tests;

public sealed class CoverPersistenceTests
{
    [Theory]
    [InlineData("https://provider.test/selected.jpg", "/storage/cover.png", "https://provider.test/selected.jpg")]
    [InlineData("https://provider.test/selected.jpg", null, "https://provider.test/selected.jpg")]
    [InlineData(null, "/storage/cover.png", "/storage/cover.png")]
    public async Task Tag_reprocessing_preserves_the_saved_cover(string? saved, string? extracted, string expected)
    {
        var book = MetadataPatchTests.Book("cover-test", "own");
        book.AudioBookInfo.ImageUrl = saved;
        var repository = new Mock<IRepository<AudioBook>>();
        repository.Setup(r => r.GetByIdAsync(book.Id, default, null)).ReturnsAsync(book);
        var metadata = new AudioBookInfo { Id = book.Id, Name = "Title", AuthorName = "Author", Chapters = [], ImageUrl = extracted };
        await new AudioBookStorageMetadataUpdatedHandler(repository.Object, Mock.Of<ICurrentUserProvider<UserInfo>>()).Handle(new(metadata));
        Assert.Equal(expected, book.AudioBookInfo.ImageUrl);
        repository.Verify(r => r.UpdateAsync(book, default, null), Times.Once);
    }
}
