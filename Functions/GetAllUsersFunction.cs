// Functions/GetAllUsersFunction.cs
//
// HTTP-triggered function that returns every user currently stored in the
// Users table, as a JSON array.
//
// References:
// - Querying entities: https://learn.microsoft.com/en-us/dotnet/api/azure.data.tables.tableclient.query


using System.Net;
using System.Text.Json;
using Azure.Data.Tables;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using UserFunctions.Models;

namespace UserFunctions.Functions;

public class GetAllUsersFunction
{
    private readonly ILogger<GetAllUsersFunction> _logger;
    private readonly TableServiceClient _tableServiceClient;
    private readonly string _tableName;

    public GetAllUsersFunction(
        ILogger<GetAllUsersFunction> logger,
        TableServiceClient tableServiceClient,
        IConfiguration configuration)
    {
        _logger = logger;
        _tableServiceClient = tableServiceClient;
        _tableName = configuration["UsersTableName"] ?? "Users";
    }

    [Function("GetAllUsers")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "users")] HttpRequestData req)
    {
        _logger.LogInformation("GetAllUsers: request received.");

        var tableClient = _tableServiceClient.GetTableClient(_tableName);
        await tableClient.CreateIfNotExistsAsync();

        var users = new List<UserDto>();
        // AsyncPageable transparently pages through the table; Query<T> without a
        // filter returns every entity in the table (a full partition scan on "User").
        await foreach (var entity in tableClient.QueryAsync<UserEntity>(filter: $"PartitionKey eq 'User'"))
        {
            users.Add(UserDto.FromEntity(entity));
        }

        _logger.LogInformation("GetAllUsers: returning {Count} user(s).", users.Count);

        var response = req.CreateResponse(HttpStatusCode.OK);
        response.Headers.Add("Content-Type", "application/json; charset=utf-8");
        await response.WriteStringAsync(JsonSerializer.Serialize(users));
        return response;
    }
}