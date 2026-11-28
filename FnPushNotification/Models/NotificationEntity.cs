using Azure;
using Azure.Data.Tables;

namespace FnPushNotification.Models
{
    public class NotificationEntity : ITableEntity
    {
        public string PartitionKey { get; set; } = string.Empty;
        public string RowKey { get; set; } = string.Empty;
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }

        public int IdUser { get; set; }
        public string? Message { get; set; } = null;
        public int Type { get; set; }
        public int IdRequest { get; set; }
    }
}
