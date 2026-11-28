using Azure.Messaging.ServiceBus;
using FnPushNotification.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using System.Net;
using System.Text.Json;

namespace FnPushNotification;

public class FunctionSeedServiceBusMessages
{
    private static readonly int[] AllowedTypes = [0, 9, 12];

    [Function(nameof(FunctionSeedServiceBusMessages))]
    public async Task<HttpResponseData> SeedServiceBusMessages(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "messages/seed")] HttpRequestData req)
    {
        var query = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
        if (!int.TryParse(query["count"], out var count) || count < 1)
        {
            count = 8;
        }

        var connectionString = Environment.GetEnvironmentVariable("AzureWebJobsServiceBus");
        var queueName = Environment.GetEnvironmentVariable("ServiceBusQueueName");

        await using var client = new ServiceBusClient(connectionString);
        await using var sender = client.CreateSender(queueName);

        var batch = await sender.CreateMessageBatchAsync();

        try
        {
            for (var i = 0; i < count; i++)
            {
                var idRequest = Random.Shared.Next(1, 10000);
                var payload = new NotificationEntity
                {
                    IdUser = 1235,
                    Type = AllowedTypes[Random.Shared.Next(AllowedTypes.Length)],
                    Message = $"You have a new request in our system {idRequest}",
                    IdRequest = idRequest
                };

                var message = new ServiceBusMessage(JsonSerializer.Serialize(payload))
                {
                    ContentType = "application/json"
                };

                if (!batch.TryAddMessage(message))
                {
                    await sender.SendMessagesAsync(batch);
                    batch.Dispose();
                    batch = await sender.CreateMessageBatchAsync();

                    if (!batch.TryAddMessage(message))
                    {
                        throw new InvalidOperationException("Message exceeds the maximum batch size.");
                    }
                }
            }

            if (batch.Count > 0)
            {
                await sender.SendMessagesAsync(batch);
            }
        }
        finally
        {
            batch.Dispose();
        }

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteStringAsync($"Sent {count} message(s) to Service Bus.");
        return response;
    }
}