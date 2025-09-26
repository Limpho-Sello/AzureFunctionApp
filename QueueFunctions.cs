using System.Text.Json;
using System.IO;
using System.Threading.Tasks;
using Azure.Storage.Queues;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
namespace AzureFunctionApp
{
    public class QueueFunctions
    {
        private readonly ILogger _logger;
        private readonly string _queueConnection;

        public QueueFunctions(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<QueueFunctions>();
            _queueConnection = Environment.GetEnvironmentVariable("QUEUE_CONNECTION");
        }

         // Write to Queue (HTTP Trigger)
        [Function("WriteToQueue")]
        public async Task<HttpResponseData> WriteToQueue(
            [HttpTrigger(AuthorizationLevel.Function, "post", Route = "queue/{queueName}")]
        HttpRequestData req,
            string queueName)
        {
            var body = await new StreamReader(req.Body).ReadToEndAsync();

            var queueClient = new QueueClient(_queueConnection, queueName);
            await queueClient.CreateIfNotExistsAsync();

            if (queueClient.Exists())
            {
                await queueClient.SendMessageAsync(body);
                _logger.LogInformation($"Message sent to queue '{queueName}': {body}");
            }
            else
            {
                _logger.LogError($"Queue '{queueName}' does not exist and could not be created.");
            }

            var response = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await response.WriteStringAsync($"Message added to queue '{queueName}'.");
            return response;
        }


        // Read from Queue (Queue Trigger)
        [Function("ReadFromQueue")]
        public void ReadFromQueue(
        [QueueTrigger("orders", Connection = "QUEUE_CONNECTION")] string queueMessage)
        {
            _logger.LogInformation($"Queue message received from 'orders': {queueMessage}");

            try
            {
                var order = JsonSerializer.Deserialize<Dictionary<string, object>>(queueMessage);
                if (order != null)
                {
                    _logger.LogInformation($"Parsed OrderId: {order.GetValueOrDefault("OrderId")}, " +
                                           $"Product: {order.GetValueOrDefault("Product")}, " +
                                           $"Quantity: {order.GetValueOrDefault("Quantity")}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Message could not be deserialized as JSON. Error: {ex.Message}");
            }
        }

    }
}
