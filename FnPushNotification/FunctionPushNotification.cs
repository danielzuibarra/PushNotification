using Azure.Messaging.ServiceBus;
using FnPushNotification.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace FnPushNotification;

public static class FunctionPushNotification
{
    private const string PARTITION_KEY = "Notification";

    [Function("negotiate")]
    public static IActionResult Negotiate(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequest req,
        [SignalRConnectionInfoInput(HubName = "%SignalRHubName%", ConnectionStringSetting = "AzureSignalRConnectionString")] SignalRConnectionInfo connectionInfo)
    {
        // Filter by user is needed before signal R sends notifications to the client.
        // Requires authentication and authorization to be implemented in the application.
        return new OkObjectResult(connectionInfo);
    }

    [Function("processPushNotification")]
    public static async Task<GetMessageResult?> ProcessPushNotification(
        [ServiceBusTrigger("%ServiceBusQueueName%", Connection = "AzureWebJobsServiceBus")]
        ServiceBusReceivedMessage message,
        ServiceBusMessageActions messageActions,
        FunctionContext context)
    {
        var notification = GetNotificion(message);

        await messageActions.CompleteMessageAsync(message);

        return new GetMessageResult
        {
            Notification = notification,
            SignalRMessage = new SignalRMessageAction("newNotification")
            {
                // UserId = notification.IdUser.ToString(),
                Arguments = [notification]
            }
        };
    }

    private static NotificationEntity GetNotificion(ServiceBusReceivedMessage messageQueue)
    {
        var notification = messageQueue.Body.ToObjectFromJson<NotificationEntity>(
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("JSON is not valid.");

        notification.RowKey = Guid.NewGuid().ToString();
        notification.PartitionKey = PARTITION_KEY;

        return notification;
    }

    

}