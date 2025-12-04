using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HierarchyApp.Models;

public class HierarchyRow
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = null!;

    [BsonElement("parentId")]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? ParentId { get; set; }

    [BsonElement("ancestorIds")]
    public List<string> AncestorIds { get; set; } = new();

    [BsonElement("title")]
    public string Title { get; set; } = null!;

    [BsonElement("level")]
    public int Level { get; set; }

    [BsonIgnore]
    public bool HasChildren { get; set; }
}

public class HierarchyRowDto
{
    public string Id { get; set; } = null!;
    public string? ParentId { get; set; }
    public List<string> AncestorIds { get; set; } = new();
    public string Title { get; set; } = null!;
    public int Level { get; set; }
    public bool HasChildren { get; set; }
}
