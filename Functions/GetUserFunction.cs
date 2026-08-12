// Functions/GetUserFunction.cs
//
// HTTP-triggered function that accepts a user id (route parameter) and returns
// the matching user as JSON, or 404 if no such user exists.
//
// References:
// - Route parameters in HTTP triggers: https://learn.microsoft.com/en-us/azure/azure-functions/functions-bindings-http-webhook-trigger?tabs=isolated-process&pivots=programming-language-csharp#customize-the-http-endpoint
// - Point read with GetEntityAsync: https://learn.microsoft.com/en-us/dotnet/api/azure.data.tables.tableclient.getentityasync



using System.Net;
using System.Text.Json;
using Azure;
using Azure.Data.Tables;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using UserFunctions.Models;

namespace UserFunctions.Functions;

public class GetUserFunction
{
    private readonly ILogger<GetUserFunction> _logger;
    private readonly TableServiceClient _tableServiceClient;
    private readonly string _tableName;

    public GetUserFunction(
        ILogger<GetUserFunction> logger,
        TableServiceClient tableServiceClient,
        IConfiguration configuration)
    {
        _logger = logger;
        _tableServiceClient = tableServiceClient;
        _tableName = configuration["UsersTableName"] ?? "Users";
    }

    [Function("GetUser")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "users/{id}")] HttpRequestData req,
        string id)
    {
        _logger.LogInformation("GetUser: request received for id {UserId}.", id);

        if (string.IsNullOrWhiteSpace(id))
        {
            return await BuildResponse(req, HttpStatusCode.BadRequest, new { error = "User id must be supplied in the route." });
        }

        var tableClient = _tableServiceClient.GetTableClient(_tableName);

        try
        {
            var entity = await tableClient.GetEntityAsync<UserEntity>(partitionKey: "User", rowKey: id);
            return await BuildResponse(req, HttpStatusCode.OK, UserDto.FromEntity(entity.Value));
        }
        catch (RequestFailedException ex) when (ex.Status == (int)HttpStatusCode.NotFound)
        {
            _logger.LogInformation("GetUser: no user found with id {UserId}.", id);
            return await BuildResponse(req, HttpStatusCode.NotFound, new { error = $"No user found with id '{id}'." });
        }
    }

    private static async Task<HttpResponseData> BuildResponse(HttpRequestData req, HttpStatusCode status, object payload)
    {
        var response = req.CreateResponse(status);
        response.Headers.Add("Content-Type", "application/json; charset=utf-8");
        await response.WriteStringAsync(JsonSerializer.Serialize(payload));
        return response;
    }
}