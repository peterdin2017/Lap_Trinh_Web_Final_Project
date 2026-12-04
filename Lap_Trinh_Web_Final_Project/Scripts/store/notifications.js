(function () {
    "use strict";
    var root = document.querySelector("[data-notifications]");
    if (!root) return;

    var toggle = root.querySelector("[data-notifications-toggle]");
    var dropdown = root.querySelector("[data-notifications-dropdown]");
    var list = root.querySelector("[data-notifications-list]");
    var badge = root.querySelector("[data-notifications-badge]");
    var markAll = root.querySelector("[data-notifications-mark-all]");
    var token = root.querySelector("input[name='__RequestVerificationToken']");
    var hubProxy = null;
    var hubConnection = null;

    function setCount(value) {
        var count = Math.max(0, parseInt(value, 10) || 0);
        badge.textContent = count > 99 ? "99+" : String(count);
        badge.hidden = count === 0;
        toggle.setAttribute("aria-label", count ? "Thông báo, " + count + " chưa đọc" : "Thông báo");
    }
    function parseDate(value) {
        var match = /\/Date\((\d+)\)\//.exec(value || "");
        var date = new Date(match ? Number(match[1]) : value);
        return isNaN(date.getTime()) ? null : date;
    }
    function relativeTime(value) {
        var date = parseDate(value);
        if (!date) return "";
        var seconds = Math.max(0, Math.floor((Date.now() - date.getTime()) / 1000));
        if (seconds < 60) return "Vừa xong";
        if (seconds < 3600) return Math.floor(seconds / 60) + " phút trước";
        if (seconds < 86400) return Math.floor(seconds / 3600) + " giờ trước";
        if (seconds < 604800) return Math.floor(seconds / 86400) + " ngày trước";
        return date.toLocaleDateString("vi-VN") + " " + date.toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" });
    }
    function typeIcon(type) {
        if (type === "ORDER_COMPLETED") return ["ORDER_COMPLETED", "bi-check-circle-fill"];
        if (type === "ORDER_CANCELLED") return ["ORDER_CANCELLED", "bi-x-circle-fill"];
        return [type || "ORDER", "bi-box-seam-fill"];
    }
    function makeItem(item) {
        var a = document.createElement("a");
        a.className = "store-notifications__item " + (item.isRead ? "is-read" : "is-unread");
        a.href = item.referenceUrl || "/Account/Orders";
        a.setAttribute("data-notification-id", item.notificationId);
        a.setAttribute("data-read", item.isRead ? "true" : "false");

        var icon = document.createElement("span");
        icon.className = "store-notifications__icon " + typeIcon(item.type)[0];
        var iconGlyph = document.createElement("i");
        iconGlyph.className = "bi " + typeIcon(item.type)[1];
        iconGlyph.setAttribute("aria-hidden", "true");
        icon.appendChild(iconGlyph);

        var copy = document.createElement("span");
        copy.className = "store-notifications__copy";
        var title = document.createElement("strong");
        title.textContent = item.title || "Thông báo đơn hàng";
        var message = document.createElement("span");
        message.className = "store-notifications__message";
        message.textContent = item.message || "";
        var time = document.createElement("time");
        time.textContent = relativeTime(item.createdAt);
        time.setAttribute("datetime", item.createdAt || "");
        copy.appendChild(title); copy.appendChild(message); copy.appendChild(time);

        var dot = document.createElement("span");
        dot.className = "store-notifications__dot";
        dot.setAttribute("aria-hidden", "true");
        a.appendChild(icon); a.appendChild(copy); a.appendChild(dot);
        return a;
    }
    function render(items) {
        list.innerHTML = "";
        if (!items || !items.length) {
            var empty = document.createElement("div");
            empty.className = "store-notifications__empty";
            empty.innerHTML = '<i class="bi bi-bell-slash" aria-hidden="true"></i><span>Bạn chưa có thông báo nào.</span>';
            list.appendChild(empty);
            return;
        }
        items.slice(0, 15).forEach(function (item) { list.appendChild(makeItem(item)); });
    }
    function request(url, data) {
        var isPost = data !== null;
        var options = { method: isPost ? "POST" : "GET", credentials: "same-origin", headers: { "X-Requested-With": "XMLHttpRequest" } };
        if (isPost) {
            options.headers["Content-Type"] = "application/x-www-form-urlencoded; charset=UTF-8";
            options.body = "__RequestVerificationToken=" + encodeURIComponent(token ? token.value : "") + "&" + data;
        }
        return fetch(url, options).then(function (response) {
            return response.json().catch(function () { return {}; }).then(function (result) {
                if (!response.ok || result.success === false) {
                    throw new Error(result.message || "Không thể tải/cập nhật thông báo.");
                }
                return result;
            });
        });
    }
    function refresh() {
        return request(root.getAttribute("data-recent-url"), null).then(function (data) {
            if (data.success) { render(data.notifications || []); setCount(data.unreadCount); }
        });
    }
    function showLoadError(error) {
        list.innerHTML = "";
        var message = document.createElement("div");
        message.className = "store-notifications__empty";
        message.textContent = error && error.message
            ? error.message
            : "Không tải được thông báo. Vui lòng thử lại.";
        list.appendChild(message);
    }
    function markOne(id) {
        var url = (root.getAttribute("data-mark-url") || "/Notifications/MarkAsRead?id=__id__")
            .replace("__id__", encodeURIComponent(id));
        return request(url, "id=" + encodeURIComponent(id))
            .then(function (data) { if (data.success) setCount(data.unreadCount); });
    }
    function showToast(item) {
        var toast = document.createElement("div");
        toast.className = "store-notifications__toast";
        toast.innerHTML = '<i class="bi bi-bell-fill" aria-hidden="true"></i><div><strong></strong><span></span></div>';
        toast.querySelector("strong").textContent = item.title || "Thông báo mới";
        toast.querySelector("span").textContent = item.message || "Bạn có cập nhật mới về đơn hàng.";
        document.body.appendChild(toast);
        window.setTimeout(function () { toast.remove(); }, 5000);
        refresh().catch(function () { });
    }

    toggle.addEventListener("click", function () {
        var opening = dropdown.hidden;
        dropdown.hidden = !opening;
        toggle.setAttribute("aria-expanded", opening ? "true" : "false");
        if (opening) refresh().catch(showLoadError);
    });
    document.addEventListener("click", function (event) {
        if (!root.contains(event.target)) {
            dropdown.hidden = true;
            toggle.setAttribute("aria-expanded", "false");
        }
    });
    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape") {
            dropdown.hidden = true;
            toggle.setAttribute("aria-expanded", "false");
        }
    });
    list.addEventListener("click", function (event) {
        var item = event.target.closest("[data-notification-id]");
        if (!item || item.getAttribute("data-read") === "true") return;
        event.preventDefault();
        var href = item.href;
        markOne(item.getAttribute("data-notification-id"))
            .catch(function () { })
            .then(function () { window.location.href = href; });
    });
    markAll.addEventListener("click", function () {
        request(root.getAttribute("data-mark-all-url"), "")
            .then(function (data) {
                if (!data.success) return;
                setCount(0);
                Array.prototype.forEach.call(list.querySelectorAll("[data-notification-id]"), function (item) {
                    item.setAttribute("data-read", "true");
                    item.classList.remove("is-unread");
                    item.classList.add("is-read");
                });
            }).catch(function () { });
    });

    refresh().catch(function (error) {
        console.error("Không tải được thông báo.", error);
    });
    // Keep the dropdown current even if SignalR is temporarily disconnected.
    window.setInterval(function () {
        if (document.visibilityState === "visible") refresh().catch(function () { });
    }, 20000);
    if (window.jQuery && jQuery.hubConnection) {
        request(root.getAttribute("data-ticket-url"), null).then(function (data) {
            if (!data.success || !data.ticket) return;
            hubConnection = jQuery.hubConnection("/supportChatHub", { qs: { ticket: data.ticket } });
            hubProxy = hubConnection.createHubProxy("supportChatHub");
            hubProxy.on("receiveNotification", showToast);
            return hubConnection.start();
        }).catch(function () { });
    }
})();
