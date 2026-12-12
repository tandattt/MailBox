namespace Mailbox.Models;

public static class Paging
{
    public const int PageSize = 10;

    public static string NormalizeSort(string? sort) =>
        string.Equals(sort, "oldest", StringComparison.OrdinalIgnoreCase) ? "oldest" : "newest";

    public static int ClampPage(int requestedPage, int totalCount, int pageSize = PageSize) =>
        Math.Clamp(requestedPage, 1, Math.Max(1, (totalCount + pageSize - 1) / pageSize));
}
