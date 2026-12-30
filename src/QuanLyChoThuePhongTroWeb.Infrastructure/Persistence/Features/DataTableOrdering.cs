using System;
using System.Linq;
using System.Linq.Expressions;

namespace QuanLyChoThuePhongTroWeb.Infrastructure.Persistence.Features;

internal static class DataTableOrdering
{
    public static IOrderedQueryable<T> OrderByDirection<T, TKey>(
        this IQueryable<T> query, Expression<Func<T, TKey>> key, string? direction) =>
        direction == "asc" ? query.OrderBy(key) : query.OrderByDescending(key);

    public static IOrderedQueryable<T> ThenByDirection<T, TKey>(
        this IOrderedQueryable<T> query, Expression<Func<T, TKey>> key, string? direction) =>
        direction == "asc" ? query.ThenBy(key) : query.ThenByDescending(key);
}
