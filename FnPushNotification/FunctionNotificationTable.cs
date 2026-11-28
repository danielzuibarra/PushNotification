using Azure;
using Azure.Data.Tables;
using FnPushNotification.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace FnPushNotification;

public class FunctionNotificationTable
{
    private readonly TableClient tableClient;

    public FunctionNotificationTable(TableClient tableClient)
    {
        this.tableClient = tableClient;
    }

    [Function("GetUserNotifications")]
    public async Task<IActionResult> GetUserNotificationsRun([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "notifications/user")] HttpRequest req)
    {
        // For demonstration purposes, we are using a hardcoded user ID. In a real application, you would retrieve the user ID from the authenticated user's context or claims.
        int idUser = 1235;
        var lista = new List<NotificationEntity>();

        FormattableString filtro = $"PartitionKey eq {"Notification"} and IdUser eq {idUser}";
        string condicion = TableClient.CreateQueryFilter(filtro);

        await foreach (TableEntity entidad in tableClient.QueryAsync<TableEntity>(condicion))
        {
            lista.Add(new NotificationEntity
            {
                PartitionKey = entidad.PartitionKey,
                RowKey = entidad.RowKey,
                IdUser = (int)(entidad.GetInt64("IdUser") ?? 0),
                Message = entidad.GetString("Message"),
                IdRequest = (int)(entidad.GetInt64("IdRequest") ?? 0),
                Type = (int)(entidad.GetInt64("Type") ?? 0)
            });
        }
        return new OkObjectResult(lista);
    }

    [Function("DeleteNotificationsByUser")]
    public async Task<IActionResult> DeleteNotificationsByUser([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "notifications/user")] HttpRequest req)
    {
        // For demonstration purposes, we are using a hardcoded user ID. In a real application, you would retrieve the user ID from the authenticated user's context or claims.
        int idUser = 1235;
        FormattableString filtro = $"PartitionKey eq {"Notification"} and IdUser eq {idUser}";
        string condicion = TableClient.CreateQueryFilter(filtro);
        await foreach (TableEntity entidad in tableClient.QueryAsync<TableEntity>(condicion))
        {
            await tableClient.DeleteEntityAsync(entidad.PartitionKey, entidad.RowKey);
        }
        return new OkResult();
    }

    [Function("DeleteNotificationByRow")]
    public async Task<IActionResult> DeleteNotificationByRow([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "notifications/row/{rowKey}")] HttpRequest req, string rowKey)
    {
        if (string.IsNullOrEmpty(rowKey))
        {
            return new BadRequestObjectResult("RowKey parameter is required.");
        }
        try
        {
            await tableClient.DeleteEntityAsync("Notification", rowKey);
            return new OkResult();
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return new NotFoundObjectResult($"Notification with RowKey '{rowKey}' not found.");
        }
    }

}