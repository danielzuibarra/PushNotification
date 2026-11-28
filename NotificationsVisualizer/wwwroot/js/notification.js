$('#a_BellContador').show();

const connection = new signalR.HubConnectionBuilder()
    .withUrl(`${ApiConnectionString}/api/`)
    .configureLogging(signalR.LogLevel.Information)
    .build();


connection.on('newNotification', newNotification);
connection.onclose(() => console.log('disconnected'));

console.log('connecting...');
connection.start()
    .then()
    .catch(console.error);

let counter = 0;

const TYPE_9 = 9;
const TYPE_12 = 12;
const TYPE9URL = '/Type9';
const TYPE12URL = '/Type12';
var notificationsTable;

/**Da el formato a la tabla de notificacicones*/
$('#a_BellContador').click(function () {
    if (notificationsTable == undefined) {
        fnDefineTable();
    }
});

function fnDefineTable() {
    notificationsTable = $("#modalNotifTabla").DataTable({
        "dom": 'tp',
        "bPaginate": true,
        "bAutoWidth": false,
        "sPagingType": 'simple',
        "pageLength": 10,
        "bSort": false,
        "oLanguage": {
            "sEmptyTable": "There aren't notifications.",
            "oPaginate": {
                "sNext": "next",
                "sPrevious": "previous"
            }
        }
    });
}

function fnGetNotificationElement(message) {
    counter++;

    var url = message.type === TYPE_9 ? TYPE9URL : (message.type === TYPE_12 ? TYPE12URL : '#');

    if (message.type == 0) {
        return `<tr>
                    <td style="text-align:center">${counter}</td>
                    <td>
                        <a href="javascript:void(0);" onclick="fnDeleteNotification('${message.rowKey}')">${message.message}</a>
                    </td>
            </tr>`;
    } else {
        return `<tr>
                    <td style="text-align:center">${counter}</td>
                    <td>
                        <a href="${url}?IdRequest=${message.idRequest}" onclick="fnDeleteNotification('${message.rowKey}')">${message.message}</a>
                    </td>
            </tr>`;
    }
}

// This function is called when a new notification is received from the SignalR hub.
function newNotification(notification) {
    console.log("on newMessage", notification);
    var normalizedNotifications = normalizeKeys(notification);
    alertify.message(`<b>Notification:</b> ${normalizedNotifications.message}`);
    $('#tbodyModalNotif').append(fnGetNotificationElement(normalizedNotifications));

        $("#bellContador").text(counter);
        $('#bellContador').show();
}

// This function loads the notifications for the user by making an AJAX GET request to the server.
function fnLoadNotifications() {
    $.ajax({
        url: uriGetUserNotifications,
        type: "GET",
        dataType: "json",
        contentType: "application/json",
        success: function (data) {
            if (notificationsTable != undefined) {
                $("#modalNotifTabla").dataTable().fnDestroy();
            }

            $('#tbodyModalNotif').empty();
            counter = 0;

            if (Array.isArray(data)) {

                data.forEach(function (notificacion) {
                    $('#tbodyModalNotif').append(fnGetNotificationElement(notificacion));
                });

                $('#bellContador').text(counter);
                if (data.length > 0) {
                    $('#bellContador').show();
                } else {
                    $('#bellContador').hide();
                }
            }

            if (notificationsTable != undefined) {
                fnDefineTable();
            }
        },
        error: function (XMLHttpRequest, textStatus, errorThrown) {
            alertify.error("Error getting notifications. Status: " + textStatus + " Error: " + errorThrown);
        }
    });
}

// This function is called when the window loads. It calls fnLoadNotifications to load the notifications for the user.
window.onload = function () {
    fnLoadNotifications();
};

// This function deletes all notifications for the user by making an AJAX POST request to the server.
// This function only should delete the notifications that belong to the user that is logged. 
// It should not delete notifications for other users.
// You can use any auth mechanism to identify the user and filter the notifications accordingly. For example, you can use a JWT token or a session cookie to identify the user and send it in the request header. The server should then validate the token or cookie and delete only the notifications that belong to the authenticated user.
function fnDeleteAllNotifications() {
    return $.ajax({
        url: uriDeleteAllNotifications,
        type: "DELETE",
        success: function () {
            $("#tbodyModalNotif").empty();
            $('#bellContador').hide();
            counter = 0;
            alertify.success("Notifications deleted");
            notificationsTable.clear().draw();
        },
        error: function (XMLHttpRequest, textStatus, errorThrown) {
            alertify.error("Error deleting notifications. Status: " + textStatus + " Error: " + errorThrown);
        }
    });
}

// This function deletes a specific notification for the user by making an AJAX POST request to the server.
function fnDeleteNotification(rowKey) {
    return $.ajax({
        url: `${uriDeleteNotification}/${rowKey}`,
        type: "DELETE",
        success: function () {
            fnLoadNotifications();
        }
    });
}


// Normalizes the keys of an object to have the first letter in lowercase.
function normalizeKeys(obj) {
    const result = {};
    Object.keys(obj).forEach(key => {
        const normalizedKey = key.charAt(0).toLowerCase() + key.slice(1);
        result[normalizedKey] = obj[key];
    });
    return result;
}

const uriGetUserNotifications = `${ApiConnectionString}/api/notifications/user`;
const uriDeleteAllNotifications = `${ApiConnectionString}/api/notifications/user`;
const uriDeleteNotification = `${ApiConnectionString}/api/notifications/row`;