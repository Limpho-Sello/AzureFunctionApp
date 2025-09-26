using Azure;
using Azure.Data.Tables;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;
using System.Net;

namespace AzureFunctionApp
{
    public class TableFunction
    {
        private readonly ILogger<TableFunction> _logger;

        public TableFunction(ILogger<TableFunction> logger)
        {
            _logger = logger;
        }

        [Function("StoreToTable")]
        public async Task<HttpResponseData> StoreToTable(
          [HttpTrigger(AuthorizationLevel.Function, "post", Route = "table/{tableName}")] HttpRequestData req,
          string tableName)
        {
            _logger.LogInformation($"Storing entity in table {tableName}");
            var body = await new StreamReader(req.Body).ReadToEndAsync();
            var data = JsonSerializer.Deserialize<Dictionary<string, string>>(body);

            string conn = Environment.GetEnvironmentVariable("TABLES_CONNECTION");
            var tableClient = new TableClient(conn, tableName);
            await tableClient.CreateIfNotExistsAsync();

            var entity = new TableEntity(data["PartitionKey"], data["RowKey"]);
            foreach (var kv in data)
            {
                if (kv.Key != "PartitionKey" && kv.Key != "RowKey")
                    entity[kv.Key] = kv.Value;
            }

            await tableClient.AddEntityAsync(entity);

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(new { message = "Entity stored" });
            return response;
        }
    }
}
