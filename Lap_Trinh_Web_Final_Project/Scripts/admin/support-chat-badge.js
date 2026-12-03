(function () {
    "use strict";

    if (!window.jQuery || !jQuery.hubConnection) return;

    var badge = document.querySelector("[data-support-chat-unread]");
    if (!badge) return;

    fetch(badge.getAttribute("data-ticket-url"), {
        credentials: "same-origin"
    })
        .then(function (response) {
            if (!response.ok) throw new Error("Không xác thực được Admin chat.");
            return response.json();
        })
        .then(function (data) {
            if (!data.success || !data.ticket) return;

            var connection = jQuery.hubConnection("/supportChatHub", {
                qs: { ticket: data.ticket }
            });

            var proxy = connection.createHubProxy("supportChatHub");

            proxy.on("unreadTotalUpdated", function (count) {
                count = Math.max(0, parseInt(count, 10) || 0);
                badge.textContent = count > 99 ? "99+" : String(count);
                badge.hidden = count === 0;
            });

            connection.start().fail(function (error) {
                if (window.console)
                    console.warn("Admin support badge SignalR error", error);
            });
        })
        .catch(function () { });
})();