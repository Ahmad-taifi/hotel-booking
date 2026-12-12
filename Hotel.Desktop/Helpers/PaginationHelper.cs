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
        var (skip, take) = UpdatePager(totalCount, ref currentPage, pageText, prevButton, nextButton);
        return query.Skip(skip).Take(take).ToList();
    }

    /// <summary>
    /// Clamps the current page for an already-filtered list, updates pager UI controls, and returns the page slice.
    /// </summary>
    public static List<T> ApplyPage<T>(
        IReadOnlyList<T> items,
        ref int currentPage,
        TextBlock pageText,
        Button prevButton,
        Button nextButton)
    {
        var (skip, take) = UpdatePager(items.Count, ref currentPage, pageText, prevButton, nextButton);
        return items.Skip(skip).Take(take).ToList();
    }

    private static (int Skip, int Take) UpdatePager(
        int totalCount,
        ref int currentPage,
        TextBlock pageText,
        Button prevButton,
        Button nextButton)
    {
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));

        if (currentPage < 1) currentPage = 1;
        if (currentPage > totalPages) currentPage = totalPages;

        pageText.Text = $"Page {currentPage} / {totalPages}";
        prevButton.IsEnabled = currentPage > 1;
        nextButton.IsEnabled = currentPage < totalPages;

        return ((currentPage - 1) * PageSize, PageSize);
    }
}
