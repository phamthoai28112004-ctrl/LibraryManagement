using Library.Application.Common;
using Library.Application.Features.Catalog.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Catalog;

internal static class CatalogListing
{
    /// <summary>Phân trang bình thường, hoặc trả toàn bộ trong một "trang" khi <c>all=true</c> (dùng cho dropdown).</summary>
    public static async Task<PagedResult<T>> ToPagedAsync<T>(IQueryable<T> query, CatalogListQuery paging, CancellationToken cancellationToken)
    {
        if (!paging.All) return await PagedResult<T>.CreateAsync(query, paging, cancellationToken);

        var items = await query.ToListAsync(cancellationToken);
        return new PagedResult<T> { Items = items, Page = 1, PageSize = items.Count, TotalItems = items.Count };
    }
}
