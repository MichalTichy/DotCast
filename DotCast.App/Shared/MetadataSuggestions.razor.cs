using DotCast.Infrastructure.Messaging.Base;
using DotCast.SharedKernel.Messages;
using DotCast.SharedKernel.Models;
using Microsoft.AspNetCore.Components;

namespace DotCast.App.Shared;

public partial class MetadataSuggestions : AppComponentBase
{
    [Inject] public required IMessagePublisher Messenger { get; set; }
    [Parameter] public string Title { get; set; } = "";
    [Parameter] public string Author { get; set; } = "";
    [Parameter, EditorRequired] public AudioBook Current { get; set; } = null!;
    [Parameter] public EventCallback Applied { get; set; }
    private string SearchTitle = "";
    private string SearchAuthor = "";
    private bool IsLoading;
    private string? Error;
    private IReadOnlyCollection<FoundBookInfo> Suggestions = [];
    private FoundBookInfo? Selected;
    private bool ApplyTitle = true, ApplyAuthor = true, ApplySeries = true, ApplyDescription = true, ApplyCategories = true, ApplyRating = true, ApplyCover;

    protected override async Task OnInitializedAsync()
    {
        SearchTitle = Title; SearchAuthor = Author;
        await Search();
    }

    private async Task Search()
    {
        if (IsLoading) return;
        if (string.IsNullOrWhiteSpace(SearchTitle)) { Error = Ux.Text("NameRequired"); return; }
        IsLoading = true; Error = null; Selected = null; Suggestions = [];
        try
        {
            Suggestions = await Messenger.RequestAsync<AudiobookInfoSuggestionsRequest, IReadOnlyCollection<FoundBookInfo>>(
                new(SearchTitle.Trim(), 10, SearchAuthor.Trim()), PageCancellationTokenSource.Token);
            Selected = Suggestions.FirstOrDefault();
            ApplyCover = string.IsNullOrWhiteSpace(Current.AudioBookInfo.ImageUrl);
        }
        catch (OperationCanceledException) when (PageCancellationTokenSource.IsCancellationRequested) { }
        catch (Exception) { Error = Ux.Text("SuggestionsFailed"); }
        finally { IsLoading = false; }
    }

    private async Task Apply()
    {
        if (Selected is not { } suggestion) return;
        var info = Current.AudioBookInfo;
        if (ApplyTitle) info.Name = suggestion.Title;
        if (ApplyAuthor) info.AuthorName = suggestion.Author;
        if (ApplySeries && !string.IsNullOrWhiteSpace(suggestion.SeriesName))
        {
            info.SeriesName = suggestion.SeriesName;
            info.OrderInSeries = suggestion.OrderInSeries;
        }
        if (ApplyDescription && !string.IsNullOrWhiteSpace(suggestion.Description)) info.Description = suggestion.Description;
        if (ApplyCategories && suggestion.Categories.Count > 0) info.Categories = suggestion.Categories.ToList();
        if (ApplyRating && suggestion.PercentageRating > 0) Current.Rating = suggestion.PercentageRating;
        if (ApplyCover && !string.IsNullOrWhiteSpace(suggestion.ImgUrl)) info.ImageUrl = suggestion.ImgUrl;
        await Applied.InvokeAsync();
    }
}
