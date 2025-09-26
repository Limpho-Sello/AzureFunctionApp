using Azure;
using Azure.Storage.Files.Shares;
using Azure.Storage.Files.Shares.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace AzureFunctionApp
{
    public class FileFunction
    {
        private readonly ILogger<FileFunction> _logger;

        public FileFunction(ILogger<FileFunction> logger)
        {
            _logger = logger;
        }

        [Function("WriteToFileShare")]
        public async Task<HttpResponseData> WriteToFileShare(
             [HttpTrigger(AuthorizationLevel.Function, "post", Route = "fileshare/{shareName}/{filePath}")] HttpRequestData req,
             string shareName,
             string filePath)
        {
            _logger.LogInformation($"Uploading file to share {shareName}, path {filePath}");

            string conn = Environment.GetEnvironmentVariable("FILES_CONNECTION");
            var shareClient = new ShareClient(conn, shareName);
            await shareClient.CreateIfNotExistsAsync();

            string directoryName = Path.GetDirectoryName(filePath);
            ShareDirectoryClient dirClient = shareClient.GetRootDirectoryClient();
            if (!string.IsNullOrEmpty(directoryName))
            {
                foreach (var part in directoryName.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    dirClient = dirClient.GetSubdirectoryClient(part);
                    await dirClient.CreateIfNotExistsAsync();
                }
            }

            byte[] contentBytes;
            using (var ms = new MemoryStream())
            {
                await req.Body.CopyToAsync(ms);
                contentBytes = ms.ToArray();
            }

            var fileClient = dirClient.GetFileClient(Path.GetFileName(filePath));
            await fileClient.CreateAsync(contentBytes.Length);
            await fileClient.UploadRangeAsync(new Azure.HttpRange(0, contentBytes.Length), new MemoryStream(contentBytes));

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Log file '{filePath}' created in '{shareName}' with body content.");
            return response;
        }
    }
}
