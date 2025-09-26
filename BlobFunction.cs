using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;

namespace AzureFunctionApp
{
    public class BlobFunction
    {
        private readonly ILogger<BlobFunction> _logger;

        public BlobFunction(ILogger<BlobFunction> logger)
        {
            _logger = logger;
        }

        [Function("UploadToBlob")]
        public async Task<HttpResponseData> UploadToBlob(
           [HttpTrigger(AuthorizationLevel.Function, "post", Route = "blob/{containerName}/{fileName}")] HttpRequestData req,
           string containerName,
           string fileName)
        {
            _logger.LogInformation($"Uploading blob {fileName} in {containerName}");

            string conn = Environment.GetEnvironmentVariable("BLOB_CONNECTION");
            var blobService = new BlobServiceClient(conn);
            var container = blobService.GetBlobContainerClient(containerName);
            await container.CreateIfNotExistsAsync();

            byte[] contentBytes;
            using (var ms = new MemoryStream())
            {
                await req.Body.CopyToAsync(ms);
                contentBytes = ms.ToArray();
            }

            var blobClient = container.GetBlobClient(fileName);
            using var stream = new MemoryStream(contentBytes);
            await blobClient.UploadAsync(stream, overwrite: true);

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(new { message = "Uploaded", uri = blobClient.Uri.ToString() });
            return response;
        }
    }

}