using Bunit;
using DotCast.App.Pages;
using DotCast.App.Shared;
using DotCast.Infrastructure.AppUser;
using DotCast.Infrastructure.CurrentUserProvider;
using DotCast.Infrastructure.Messaging.Base;
using DotCast.SharedKernel.Messages;
using DotCast.SharedKernel.Models;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace DotCast.Library.Mcp.Tests;

public sealed class MetadataSuggestionsUiTests
{
    [Fact]
    public void Selecting_only_a_cover_marks_the_editor_dirty_and_saves_it_only_on_Save()
    {
        using var context = new BunitContext();
        var book = MetadataPatchTests.Book();
        var messenger = new Mock<IMessagePublisher>();
        messenger.Setup(m => m.RequestAsync<AudioBookDetailRequest, AudioBook?>(It.IsAny<AudioBookDetailRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(book);
        messenger.Setup(m => m.RequestAsync<AudiobookInfoSuggestionsRequest, IReadOnlyCollection<FoundBookInfo>>(It.IsAny<AudiobookInfoSuggestionsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new("Provider title", "Provider author", null, null, 0, "https://provider.test/cover.jpg", 0, [])]);
        context.Services.AddSingleton(messenger.Object);
        context.Services.AddSingleton(Mock.Of<ICurrentUserProvider<UserInfo>>());
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var editor = context.Render<AudioBookEdit>(parameters => parameters.Add(p => p.Id, book.Id));
        editor.Find("#edit-tab-suggestions").Click();
        editor.WaitForAssertion(() => Assert.Single(editor.FindAll(".suggestion-result")));
        var fields = editor.FindAll(".suggestion-compare input[type=checkbox]");
        for (var index = 0; index < fields.Count - 1; index++) editor.FindAll(".suggestion-compare input[type=checkbox]")[index].Change(false);
        editor.Find(".suggestion-compare .primary-action").Click();
        Assert.Equal("Title", book.AudioBookInfo.Name);
        Assert.Equal("https://provider.test/cover.jpg", book.AudioBookInfo.ImageUrl);
        var save = editor.Find(".editor-save-bar .secondary-action");
        Assert.False(save.HasAttribute("disabled"));
        messenger.Verify(m => m.ExecuteAsync(It.IsAny<SaveAudioBookRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        save.Click();
        editor.WaitForAssertion(() => messenger.Verify(m => m.ExecuteAsync(It.Is<SaveAudioBookRequest>(r => r.AudioBook == book), It.IsAny<CancellationToken>()), Times.Once));
        Assert.True(editor.Find(".editor-save-bar .secondary-action").HasAttribute("disabled"));
    }

    [Fact]
    public void Empty_provider_fields_keep_the_existing_values_and_cover()
    {
        using var context = new BunitContext();
        var book = MetadataPatchTests.Book();
        book.AudioBookInfo.ImageUrl = "https://local.test/cover.png";
        book.AudioBookInfo.SeriesName = "Existing series";
        book.AudioBookInfo.Categories = [Category.Thrillers];
        var messenger = new Mock<IMessagePublisher>();
        messenger.Setup(m => m.RequestAsync<AudiobookInfoSuggestionsRequest, IReadOnlyCollection<FoundBookInfo>>(It.IsAny<AudiobookInfoSuggestionsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new("Provider title", "Provider author", null, null, 0, null, 0, [])]);
        context.Services.AddSingleton(messenger.Object);
        context.Services.AddSingleton(Mock.Of<ICurrentUserProvider<UserInfo>>());
        var panel = context.Render<MetadataSuggestions>(p => p.Add(c => c.Current, book).Add(c => c.Title, "Title"));
        panel.WaitForAssertion(() => Assert.Single(panel.FindAll(".suggestion-result")));
        panel.Find(".suggestion-compare .primary-action").Click();
        Assert.Equal("Description", book.AudioBookInfo.Description);
        Assert.Equal("Existing series", book.AudioBookInfo.SeriesName);
        Assert.Equal("https://local.test/cover.png", book.AudioBookInfo.ImageUrl);
        Assert.Equal(50, book.Rating);
        Assert.Equal(Category.Thrillers, Assert.Single(book.AudioBookInfo.Categories));
    }

    [Fact]
    public void A_failed_lookup_can_be_retried_without_changing_the_book()
    {
        using var context = new BunitContext();
        var book = MetadataPatchTests.Book();
        var messenger = new Mock<IMessagePublisher>();
        messenger.SetupSequence(m => m.RequestAsync<AudiobookInfoSuggestionsRequest, IReadOnlyCollection<FoundBookInfo>>(It.IsAny<AudiobookInfoSuggestionsRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException()).ReturnsAsync([]);
        context.Services.AddSingleton(messenger.Object);
        context.Services.AddSingleton(Mock.Of<ICurrentUserProvider<UserInfo>>());
        var panel = context.Render<MetadataSuggestions>(p => p.Add(c => c.Current, book).Add(c => c.Title, "Title"));
        panel.WaitForAssertion(() => Assert.Contains(Ux.Text("SuggestionsFailed"), panel.Find("[role=alert]").TextContent));
        panel.Find(".secondary-action").Click();
        panel.WaitForAssertion(() => Assert.Contains(Ux.Text("SuggestionsEmpty"), panel.Find("[role=status]").TextContent));
        Assert.Equal("Title", book.AudioBookInfo.Name);
    }
}
