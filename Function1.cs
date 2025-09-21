using Azure.Storage.Blobs;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

public static class OrderItemsReserver
{
    private static readonly HttpClient client = new HttpClient();

    [FunctionName("OrderItemsReserver")]
    public static async Task Run(
        [ServiceBusTrigger("order-items-queue", Connection = "ServiceBusConnection")] string orderMessage,
        ILogger log)
    {
        try
        {
            log.LogInformation($"Received order: {orderMessage}");

            // create JSON file
            string fileName = $"order-{Guid.NewGuid()}.json";
            byte[] fileBytes = Encoding.UTF8.GetBytes(orderMessage);

            // upload to blob
            var blobServiceClient = new BlobServiceClient(Environment.GetEnvironmentVariable("BlobConnection"));
            var containerClient = blobServiceClient.GetBlobContainerClient("reservations");
            await containerClient.UploadBlobAsync(fileName, new MemoryStream(fileBytes));

            log.LogInformation($"Order saved to Blob: {fileName}");
        }
        catch (Exception ex)
        {
            log.LogError($"Error: {ex.Message}");

            // call Logic App (URL saved in settings)
            var logicAppUrl = Environment.GetEnvironmentVariable("LogicAppUrl");
            var json = $"{{ \"error\": \"{ex.Message}\" }}";
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            await client.PostAsync(logicAppUrl, content);
        }
    }
}
