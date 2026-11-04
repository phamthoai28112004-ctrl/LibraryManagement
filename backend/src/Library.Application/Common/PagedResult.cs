using Microsoft.EntityFrameworkCore;

namespace Library.Application.Common;

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalItems { get; init; }

    /// <summary>Đếm rồi lấy trang hiện tại từ truy vấn đã sắp xếp và đã Select ra DTO.</summary>
    public static async Task<PagedResult<T>> CreateAsync(IQueryable<T> query, PagingQuery paging, CancellationToken cancellationToken = default)
    {
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip(paging.Skip).Take(paging.PageSize).ToListAsync(cancellationToken);
        return new PagedResult<T> { Items = items, Page = paging.Page, PageSize = paging.PageSize, TotalItems = total };
    }
}
