// Functions/CreateUserFunction.cs
//
// HTTP-triggered function that accepts a user in JSON format and stores it as
// an entity in Azure Table Storage.
//
// References:
// - HTTP trigger bindings (.NET isolated): https://learn.microsoft.com/en-us/azure/azure-functions/functions-bindings-http-webhook-trigger?tabs=isolated-process%2Cfunctionsv2%2Cfixed-delay&pivots=programming-language-csharp
// - Azure.Data.Tables UpsertEntityAsync: https://learn.microsoft.com/en-us/dotnet/api/azure.data.tables.tableclient.upsertentityasync


using System.Net;
using System.Text.Json;
using Azure.Data.Tables;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using UserFunctions.Models;

namespace UserFunctions.Functions;

public class CreateUserFunction
{
    private readonly ILogger<CreateUserFunction> _logger;
    private readonly TableServiceClient _tableServiceClient;
    private readonly string _tableName;

    public CreateUserFunction(
        ILogger<CreateUserFunction> logger,
        TableServiceClient tableServiceClient,
        IConfiguration configuration)
    {
        _logger = logger;
        _tableServiceClient = tableServiceClient;
        _tableName = configuration["UsersTableName"] ?? "Users";
    }

    [Function("CreateUser")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "users")] HttpRequestData req)
    {
        _logger.LogInformation("CreateUser: request received.");

        UserDto? userDto;
        try
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();
            userDto = JsonSerializer.Deserialize<UserDto>(body, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "CreateUser: malformed JSON body.");
            return await BuildResponse(req, HttpStatusCode.BadRequest, new { error = "Malformed JSON body." });
        }

        if (userDto is null || string.IsNullOrWhiteSpace(userDto.Id) || string.IsNullOrWhiteSpace(userDto.Name))
        {
            return await BuildResponse(req, HttpStatusCode.BadRequest,
                new { error = "Request body must include at least 'id' and 'name'." });
        }

        var tableClient = _tableServiceClient.GetTableClient(_tableName);
        await tableClient.CreateIfNotExistsAsync();

        var entity = new UserEntity
        {
            RowKey = userDto.Id,
            Name = userDto.Name,
            Email = userDto.Email ?? string.Empty,
            PhoneNumber = userDto.PhoneNumber,
            CreatedDate = DateTimeOffset.UtcNow
        };

        // Upsert so re-posting the same id updates the record instead of throwing a conflict.
        await tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace);

        _logger.LogInformation("CreateUser: stored user with id {UserId}.", userDto.Id);

        return await BuildResponse(req, HttpStatusCode.Created, UserDto.FromEntity(entity));
    }

    private static async Task<HttpResponseData> BuildResponse(HttpRequestData req, HttpStatusCode status, object payload)
    {
        var response = req.CreateResponse(status);
        response.Headers.Add("Content-Type", "application/json; charset=utf-8");
        await response.WriteStringAsync(JsonSerializer.Serialize(payload));
        return response;
    }
}