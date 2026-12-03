(function () {
    "use strict";

    var root = document.querySelector("[data-support-widget]");
    if (!root) return;

    var launcher = root.querySelector("[data-chat-open]");
    var panel = root.querySelector("[data-chat-panel]");
    var closeButton = root.querySelector("[data-chat-close]");
    var expandButton = root.querySelector("[data-chat-expand]");
    var badge = root.querySelector("[data-chat-unread]");
    var channel = root.querySelector("[data-chat-channel]");
    var channelBadge = root.querySelector("[data-chat-channel-unread]");
    var preview = root.querySelector("[data-chat-preview]");
    var lastTime = root.querySelector("[data-chat-last-time]");
    var search = root.querySelector("[data-chat-search]");
    var welcome = root.querySelector("[data-chat-empty]");
    var conversation = root.querySelector("[data-chat-conversation]");
    var messages = root.querySelector("[data-chat-messages]");
    var form = root.querySelector("[data-chat-form]");
    var input = root.querySelector("[data-chat-input]");
    var errorBox = root.querySelector("[data-chat-error]");
    var authenticated = root.getAttribute("data-authenticated") === "true";
    var proxy = null;
    var connected = false;
    var sending = false;
    var selected = false;
    var known = Object.create(null);
    var unread = 0;

    function parseDate(value) {
        if (!value) return null;
        var match = /\/Date\((\d+)\)\//.exec(value);
        var date = new Date(match ? Number(match[1]) : value);
        return isNaN(date.getTime()) ? null : date;
    }

    function formatTime(value) {
        var date = parseDate(value);
        return date ? date.toLocaleTimeString("vi-VN", {
            hour: "2-digit", minute: "2-digit"
        }) : "";
    }

    function showError(message) {
        if (!errorBox) return;
        errorBox.textContent = message || "Không thể kết nối hỗ trợ. Vui lòng thử lại.";
        errorBox.hidden = false;
    }

    function hideError() {
        if (errorBox) errorBox.hidden = true;
    }

    function setUnread(value) {
        unread = Math.max(0, value || 0);
        [badge, channelBadge].forEach(function (item) {
            if (!item) return;
            item.textContent = unread > 99 ? "99+" : String(unread);
            item.hidden = unread === 0;
        });
    }

    function updatePreview(message) {
        if (!message) return;
        if (preview) preview.textContent = message.content || "Tin nhắn mới";
        if (lastTime) lastTime.textContent = formatTime(message.createdAt);
    }

    function appendMessage(message) {
        if (!messages || !message) return;
        var id = message.messageId || (message.senderRole + ":" + message.createdAt + ":" + message.content);
        if (known[id]) return;
        known[id] = true;

        var bubble = document.createElement("div");
        bubble.className = "support-message " +
            (message.senderRole === "Customer" ? "support-message--customer" : "support-message--admin");
        var body = document.createElement("div");
        body.textContent = message.content || "";
        bubble.appendChild(body);

        var time = document.createElement("time");
        time.textContent = formatTime(message.createdAt);
        bubble.appendChild(time);
        bubble.setAttribute("data-message-search", (message.content || "").toLocaleLowerCase("vi"));
        messages.appendChild(bubble);
        updatePreview(message);
        messages.scrollTop = messages.scrollHeight;
        applySearch();
    }

    function selectChannel() {
        if (!authenticated) return;
        selected = true;
        if (channel) channel.setAttribute("aria-current", "true");
        if (welcome) welcome.hidden = true;
        if (conversation) conversation.hidden = false;
        if (!messages || messages.children.length === 0) {
            if (preview) preview.textContent = "Bắt đầu trò chuyện với cửa hàng";
        }
        if (panel && !panel.hidden) markRead();
        if (input) input.focus();
    }

    function markRead() {
        setUnread(0);
        if (connected && proxy) proxy.invoke("markAsReadByCustomer").catch(function () { });
    }

    function openPanel() {
        panel.hidden = false;
        launcher.setAttribute("aria-expanded", "true");
        if (authenticated && selected) markRead();
    }

    function closePanel() {
        panel.hidden = true;
        panel.classList.remove("is-expanded");
        launcher.setAttribute("aria-expanded", "false");
        if (expandButton) {
            expandButton.setAttribute("aria-pressed", "false");
            expandButton.setAttribute("aria-label", "Phóng to khung chat");
            expandButton.title = "Phóng to";
            var icon = expandButton.querySelector("[data-expand-icon]");
            if (icon) icon.className = "bi bi-arrows-angle-expand";
        }
    }

    function applySearch() {
        if (!messages || !search) return;
        var query = search.value.trim().toLocaleLowerCase("vi");
        Array.prototype.forEach.call(messages.children, function (item) {
            item.hidden = !!query && item.getAttribute("data-message-search").indexOf(query) < 0;
        });
    }

    launcher.addEventListener("click", openPanel);
    if (closeButton) closeButton.addEventListener("click", closePanel);
    if (channel) channel.addEventListener("click", selectChannel);
    if (search) search.addEventListener("input", applySearch);

    if (expandButton) expandButton.addEventListener("click", function () {
        var expanded = panel.classList.toggle("is-expanded");
        expandButton.setAttribute("aria-pressed", expanded ? "true" : "false");
        expandButton.setAttribute("aria-label", expanded ? "Thu nhỏ khung chat" : "Phóng to khung chat");
        expandButton.title = expanded ? "Thu nhỏ" : "Phóng to";
        var icon = expandButton.querySelector("[data-expand-icon]");
        if (icon) icon.className = expanded ? "bi bi-arrows-angle-contract" : "bi bi-arrows-angle-expand";
    });

    if (!authenticated) return;

    if (!window.jQuery || !jQuery.hubConnection) {
        showError("Thiếu thư viện kết nối hỗ trợ. Tải lại trang để thử lại.");
        return;
    }

    function getJson(url) {
        return fetch(url, {
            credentials: "same-origin",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        }).then(function (response) {
            if (!response.ok) {
                throw new Error(response.status === 401
                    ? "Vui lòng đăng nhập lại để tiếp tục trò chuyện."
                    : "Không tải được lịch sử hỗ trợ.");
            }
            return response.json();
        });
    }

    getJson(root.getAttribute("data-history-url"))
        .then(function (result) {
            var history = result.messages || [];
            history.forEach(function (message) {
                appendMessage(message);
                if (message.senderRole === "Admin" && !message.isRead) unread++;
            });
            setUnread(unread);
            if (history.length) selectChannel();
        })
        .catch(showError);

    getJson(root.getAttribute("data-ticket-url"))
        .then(function (result) {
            if (!result.success || !result.ticket)
                throw new Error(result.message || "Không xác thực được phiên hỗ trợ.");

            var connection = jQuery.hubConnection("/supportChatHub", {
                qs: { ticket: result.ticket }
            });
            proxy = connection.createHubProxy("supportChatHub");

            proxy.on("receiveAdminMessage", function (message) {
                appendMessage(message);
                if (panel.hidden || !selected) setUnread(unread + 1);
                else markRead();
            });
            proxy.on("receiveCustomerMessage", function (payload) {
                // Admin broadcasts a wrapper; the customer's own connection receives the DTO.
                appendMessage(payload && payload.message ? payload.message : payload);
            });

            return connection.start().then(function () {
                connected = true;
                hideError();
            });
        })
        .catch(showError);

    if (form && input) {
        form.addEventListener("submit", function (event) {
            event.preventDefault();
            var content = (input.value || "").trim();
            if (!content || sending) return;
            if (!connected || !proxy) {
                showError("Đang kết nối hỗ trợ, vui lòng thử lại sau giây lát.");
                return;
            }

            sending = true;
            hideError();
            var sendButton = form.querySelector("button[type='submit']");
            if (sendButton) sendButton.disabled = true;

            proxy.invoke("sendMessageFromCustomer", content)
                .then(function () { input.value = ""; })
                .catch(function (error) { showError(error && error.message); })
                .then(function () {
                    sending = false;
                    if (sendButton) sendButton.disabled = false;
                    input.focus();
                });
        });

        input.addEventListener("keydown", function (event) {
            if (event.key === "Enter" && !event.shiftKey) {
                event.preventDefault();
                if (form.requestSubmit) form.requestSubmit();
                else form.dispatchEvent(new Event("submit", { bubbles: true, cancelable: true }));
            }
        });
    }
})();
