using System.Windows.Controls;

namespace Hotel.Desktop.Helpers;

public static class PaginationHelper
{
    public const int PageSize = 10;

    /// <summary>
    /// Clamps the current page to valid bounds, updates pager UI controls, and returns the page slice.
    /// </summary>
    public static List<T> ApplyPage<T>(
        IQueryable<T> query,
        ref int currentPage,
        TextBlock pageText,
        Button prevButton,
        Button nextButton)
    {
        int totalCount = query.Count();
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));

        if (currentPage < 1) currentPage = 1;
        if (currentPage > totalPages) currentPage = totalPages;

        pageText.Text = $"Page {currentPage} / {totalPages}";
        prevButton.IsEnabled = currentPage > 1;
        nextButton.IsEnabled = currentPage < totalPages;

        return query
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();
    }
}
