namespace HierarchyApp.Models;

public class ServerSideRequest
{
    public int StartRow { get; set; }
    public int EndRow { get; set; }
    public List<string>? GroupKeys { get; set; }
    public List<FilterModel>? FilterModel { get; set; }
    public List<SortModel>? SortModel { get; set; }
}

public class FilterModel
{
    public string Field { get; set; } = null!;
    public string FilterType { get; set; } = null!;
    public string Type { get; set; } = null!;  // contains, equals, startsWith, etc.
    public string? Filter { get; set; }
}

public class SortModel
{
    public string ColId { get; set; } = null!;
    public string Sort { get; set; } = null!;  // asc or desc
}

public class ServerSideResponse<T>
{
    public List<T> RowData { get; set; } = new();
    public int RowCount { get; set; }
}
