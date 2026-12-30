using Microsoft.AspNetCore.Http;
using QuanLyChoThuePhongTroWeb.Application.Common.Models;
using System.Linq;

namespace QuanLyChoThuePhongTroWeb.Web.Helpers;

internal static class DataTableForm
{
    public static DataTableRequest Read(IFormCollection form, int defaultLength = 10)
    {
        var request = new DataTableRequest
        {
            Draw = int.TryParse(form["draw"], out var draw) ? draw : 1,
            Start = int.TryParse(form["start"], out var start) ? start : 0,
            Length = int.TryParse(form["length"], out var length) ? length : defaultLength,
            SearchValue = form["search[value]"].FirstOrDefault() ?? form["SearchValue"].FirstOrDefault()
        };

        var direction = form["order[0][dir]"].FirstOrDefault();
        if ((direction is "asc" or "desc") &&
            int.TryParse(form["order[0][column]"], out var columnIndex) && columnIndex >= 0)
        {
            request.SortColumnName = form[$"columns[{columnIndex}][data]"].FirstOrDefault();
            request.SortDirection = direction;
        }

        return request;
    }
}
