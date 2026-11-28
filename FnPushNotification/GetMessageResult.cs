using FnPushNotification.Models;
using Microsoft.Azure.Functions.Worker;

namespace FnPushNotification
{
    public class GetMessageResult
    {
        [TableOutput("Notifications", Connection = "AzureWebJobsStorage")]
        public NotificationEntity? Notification { get; set; }

        [SignalROutput(HubName = "%SignalRHubName%", ConnectionStringSetting = "AzureSignalRConnectionString")]
        public SignalRMessageAction? SignalRMessage { get; set; }
    }
}
