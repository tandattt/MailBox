namespace Mailbox.ViewModels;

public sealed class PagerModel
{
    public string PageParameter { get; set; } = "page";
    public string Anchor { get; set; } = "";
    public int Page { get; set; }
    public int TotalCount { get; set; }
    public int PageSize { get; set; } = Paging.PageSize;
    public int TotalPages => Math.Max(1, (TotalCount + PageSize - 1) / PageSize);
}
