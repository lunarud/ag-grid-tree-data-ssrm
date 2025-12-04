using MongoDB.Driver;
using HierarchyApp.Models;
using Microsoft.Extensions.Options;

namespace HierarchyApp.Services;

public class MongoDbSettings
{
    public string ConnectionString { get; set; } = null!;
    public string DatabaseName { get; set; } = null!;
    public string CollectionName { get; set; } = null!;
}

public class HierarchyService
{
    private readonly IMongoCollection<HierarchyRow> _collection;

    public HierarchyService(IOptions<MongoDbSettings> settings)
    {
        var client = new MongoClient(settings.Value.ConnectionString);
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _collection = database.GetCollection<HierarchyRow>(settings.Value.CollectionName);
        
        // Create indexes for performance
        CreateIndexes();
    }

    private void CreateIndexes()
    {
        var indexKeys = Builders<HierarchyRow>.IndexKeys
            .Ascending(x => x.ParentId)
            .Ascending(x => x.Title);
        _collection.Indexes.CreateOne(new CreateIndexModel<HierarchyRow>(indexKeys));

        var ancestorIndex = Builders<HierarchyRow>.IndexKeys.Ascending(x => x.AncestorIds);
        _collection.Indexes.CreateOne(new CreateIndexModel<HierarchyRow>(ancestorIndex));
    }

    public async Task<ServerSideResponse<HierarchyRowDto>> GetRowsAsync(ServerSideRequest request)
    {
        var filterBuilder = Builders<HierarchyRow>.Filter;
        var filters = new List<FilterDefinition<HierarchyRow>>();

        // Determine parent filter based on groupKeys (tree expansion)
        string? parentId = null;
        if (request.GroupKeys != null && request.GroupKeys.Count > 0)
        {
            parentId = request.GroupKeys.Last();
            filters.Add(filterBuilder.Eq(x => x.ParentId, parentId));
        }
        else
        {
            // Root level - items with no parent
            filters.Add(filterBuilder.Eq(x => x.ParentId, null));
        }

        // Apply title filter if present
        if (request.FilterModel != null)
        {
            foreach (var filter in request.FilterModel)
            {
                if (filter.Field == "title" && !string.IsNullOrEmpty(filter.Filter))
                {
                    var titleFilter = BuildTitleFilter(filter, parentId);
                    if (titleFilter != null)
                    {
                        // When filtering, we need to show matching items AND their ancestors
                        filters.Clear();
                        filters.Add(titleFilter);
                    }
                }
            }
        }

        var combinedFilter = filters.Count > 0 
            ? filterBuilder.And(filters) 
            : filterBuilder.Empty;

        // Build sort
        var sortBuilder = Builders<HierarchyRow>.Sort;
        SortDefinition<HierarchyRow>? sort = null;
        if (request.SortModel != null && request.SortModel.Count > 0)
        {
            var sortModel = request.SortModel.First();
            sort = sortModel.Sort == "asc"
                ? sortBuilder.Ascending(sortModel.ColId)
                : sortBuilder.Descending(sortModel.ColId);
        }
        else
        {
            sort = sortBuilder.Ascending(x => x.Title);
        }

        // Get total count
        var totalCount = await _collection.CountDocumentsAsync(combinedFilter);

        // Get paginated data
        var query = _collection.Find(combinedFilter).Sort(sort);
        
        if (request.StartRow > 0)
            query = query.Skip(request.StartRow);
        
        var pageSize = request.EndRow - request.StartRow;
        if (pageSize > 0)
            query = query.Limit(pageSize);

        var rows = await query.ToListAsync();

        // Check which rows have children
        var rowIds = rows.Select(r => r.Id).ToList();
        var childCounts = await GetChildCountsAsync(rowIds);

        var dtos = rows.Select(r => new HierarchyRowDto
        {
            Id = r.Id,
            ParentId = r.ParentId,
            AncestorIds = r.AncestorIds,
            Title = r.Title,
            Level = r.Level,
            HasChildren = childCounts.ContainsKey(r.Id) && childCounts[r.Id] > 0
        }).ToList();

        return new ServerSideResponse<HierarchyRowDto>
        {
            RowData = dtos,
            RowCount = (int)totalCount
        };
    }

    private FilterDefinition<HierarchyRow>? BuildTitleFilter(FilterModel filter, string? parentId)
    {
        var builder = Builders<HierarchyRow>.Filter;
        
        return filter.Type switch
        {
            "contains" => builder.Regex(x => x.Title, 
                new MongoDB.Bson.BsonRegularExpression(filter.Filter, "i")),
            "equals" => builder.Eq(x => x.Title, filter.Filter),
            "startsWith" => builder.Regex(x => x.Title, 
                new MongoDB.Bson.BsonRegularExpression($"^{filter.Filter}", "i")),
            "endsWith" => builder.Regex(x => x.Title, 
                new MongoDB.Bson.BsonRegularExpression($"{filter.Filter}$", "i")),
            _ => null
        };
    }

    private async Task<Dictionary<string, long>> GetChildCountsAsync(List<string> parentIds)
    {
        var result = new Dictionary<string, long>();
        
        foreach (var parentId in parentIds)
        {
            var count = await _collection.CountDocumentsAsync(
                Builders<HierarchyRow>.Filter.Eq(x => x.ParentId, parentId));
            result[parentId] = count;
        }
        
        return result;
    }

    // Helper method to get filtered rows with ancestors visible
    public async Task<ServerSideResponse<HierarchyRowDto>> GetFilteredRowsWithAncestorsAsync(
        ServerSideRequest request)
    {
        if (request.FilterModel == null || !request.FilterModel.Any())
            return await GetRowsAsync(request);

        var titleFilter = request.FilterModel.FirstOrDefault(f => f.Field == "title");
        if (titleFilter == null || string.IsNullOrEmpty(titleFilter.Filter))
            return await GetRowsAsync(request);

        var builder = Builders<HierarchyRow>.Filter;
        
        // Find all matching rows
        var matchFilter = BuildTitleFilter(titleFilter, null);
        if (matchFilter == null)
            return await GetRowsAsync(request);

        var matchingRows = await _collection.Find(matchFilter).ToListAsync();
        
        // Collect all ancestor IDs
        var allAncestorIds = matchingRows
            .SelectMany(r => r.AncestorIds)
            .Distinct()
            .ToList();
        
        var matchingIds = matchingRows.Select(r => r.Id).ToList();
        
        // Get ancestors and matching rows
        var idsToShow = allAncestorIds.Concat(matchingIds).Distinct().ToList();
        
        // For tree display, show root level items that lead to matches
        var rootFilter = builder.And(
            builder.Eq(x => x.ParentId, null),
            builder.In(x => x.Id, idsToShow)
        );

        var rows = await _collection.Find(rootFilter)
            .Sort(Builders<HierarchyRow>.Sort.Ascending(x => x.Title))
            .ToListAsync();

        var rowIds = rows.Select(r => r.Id).ToList();
        var childCounts = await GetChildCountsAsync(rowIds);

        var dtos = rows.Select(r => new HierarchyRowDto
        {
            Id = r.Id,
            ParentId = r.ParentId,
            AncestorIds = r.AncestorIds,
            Title = r.Title,
            Level = r.Level,
            HasChildren = childCounts.ContainsKey(r.Id) && childCounts[r.Id] > 0
        }).ToList();

        return new ServerSideResponse<HierarchyRowDto>
        {
            RowData = dtos,
            RowCount = dtos.Count
        };
    }

    // Seed sample data
    public async Task SeedDataAsync()
    {
        var count = await _collection.CountDocumentsAsync(Builders<HierarchyRow>.Filter.Empty);
        if (count > 0) return;

        var sampleData = new List<HierarchyRow>
        {
            new() { Id = "1", ParentId = null, AncestorIds = new(), Title = "Electronics", Level = 0 },
            new() { Id = "2", ParentId = null, AncestorIds = new(), Title = "Clothing", Level = 0 },
            new() { Id = "3", ParentId = null, AncestorIds = new(), Title = "Home & Garden", Level = 0 },
            
            new() { Id = "4", ParentId = "1", AncestorIds = new() { "1" }, Title = "Computers", Level = 1 },
            new() { Id = "5", ParentId = "1", AncestorIds = new() { "1" }, Title = "Phones", Level = 1 },
            new() { Id = "6", ParentId = "1", AncestorIds = new() { "1" }, Title = "Audio", Level = 1 },
            
            new() { Id = "7", ParentId = "2", AncestorIds = new() { "2" }, Title = "Men's Wear", Level = 1 },
            new() { Id = "8", ParentId = "2", AncestorIds = new() { "2" }, Title = "Women's Wear", Level = 1 },
            
            new() { Id = "9", ParentId = "4", AncestorIds = new() { "1", "4" }, Title = "Laptops", Level = 2 },
            new() { Id = "10", ParentId = "4", AncestorIds = new() { "1", "4" }, Title = "Desktops", Level = 2 },
            new() { Id = "11", ParentId = "4", AncestorIds = new() { "1", "4" }, Title = "Tablets", Level = 2 },
            
            new() { Id = "12", ParentId = "9", AncestorIds = new() { "1", "4", "9" }, Title = "Gaming Laptops", Level = 3 },
            new() { Id = "13", ParentId = "9", AncestorIds = new() { "1", "4", "9" }, Title = "Business Laptops", Level = 3 },
        };

        await _collection.InsertManyAsync(sampleData);
    }
}
