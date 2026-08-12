

// Models/UserEntity.cs
// Table storage entity for a user record.
// Reference: https://learn.microsoft.com/en-us/dotnet/api/azure.data.tables.itableentity


using UserFunctions.Models;

using Azure;
using Azure.Data.Tables;

namespace UserFunctions.Models;

public class UserEntity : ITableEntity
{
    // Table storage requires a PartitionKey/RowKey pair to uniquely identify an entity.
    // All users are stored in a single partition ("User") since the expected volume
    // is small; for very large user bases, consider partitioning by a prefix of the id
    // (e.g. first character) to spread load across partitions.
    // Reference: https://learn.microsoft.com/en-us/azure/storage/tables/table-storage-design-guide
    public string PartitionKey { get; set; } = "User";

    // The RowKey holds the caller-supplied user id, so lookups by id are a direct
    // point read rather than a table scan.
    public string RowKey { get; set; } = default!;

    public DateTimeOffset? Timestamp { get; set; }

    public ETag ETag { get; set; } = default!;

    public string Name { get; set; } = default!;

    public string Email { get; set; } = default!;

    public string? PhoneNumber { get; set; }

    public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Plain DTO used for the JSON request/response bodies, kept separate from the
/// table entity so we don't leak storage-specific fields (PartitionKey, ETag, etc.)
/// to API consumers.
/// </summary>
public class UserDto
{
    public string Id { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string? PhoneNumber { get; set; }
    public DateTimeOffset? CreatedDate { get; set; }

    public static UserDto FromEntity(UserEntity entity) => new()
    {
        Id = entity.RowKey,
        Name = entity.Name,
        Email = entity.Email,
        PhoneNumber = entity.PhoneNumber,
        CreatedDate = entity.CreatedDate
    };
}