(function () {
    "use strict";
    var root = document.querySelector("[data-admin-chat]");
    if (!root) return;

    var list = root.querySelector("[data-admin-conversations]");
    var search = root.querySelector("[data-admin-search]");
    var total = root.querySelector("[data-admin-total]");
    var empty = root.querySelector("[data-admin-empty]");
    var active = root.querySelector("[data-admin-active]");
    var messages = root.querySelector("[data-admin-messages]");
    var form = root.querySelector("[data-admin-form]");
    var input = root.querySelector("[data-admin-input]");
    var error = root.querySelector("[data-admin-error]");
    var customerName = root.querySelector("[data-customer-name]");
    var customerContact = root.querySelector("[data-customer-contact]");
    var customerAvatar = root.querySelector("[data-customer-avatar]");
    var ordersLink = root.querySelector("[data-customer-orders]");
    var currentId = 0;
    var connection = null;
    var proxy = null;
    var conversations = [];
    var known = Object.create(null);
    var connected = false;
    var sending = false;

    function dateValue(value) {
        var match = /\/Date\((\d+)\)\//.exec(value || "");
        var date = new Date(match ? Number(match[1]) : value);
        return isNaN(date.getTime()) ? null : date;
    }

    function time(value) {
        var date = dateValue(value);
        return date ? date.toLocaleTimeString("vi-VN", {
            hour: "2-digit",
            minute: "2-digit"
        }) : "";
    }

    function showError(message) {
        if (!error) return;
        error.textContent = message || "Không thể kết nối hệ thống chat.";
        error.hidden = false;
    }

    function hideError() {
        if (error) error.hidden = true;
    }

    function request(url) {
        return fetch(url, {
            credentials: "same-origin",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        }).then(function (response) {
            if (!response.ok) {
                throw new Error("Yêu cầu chat thất bại (" + response.status + ").");
            }
            return response.json();
        });
    }

    function setMessageList(items) {
        messages.innerHTML = "";
        known = Object.create(null);
        (items || []).forEach(addMessage);
        messages.scrollTop = messages.scrollHeight;
    }

    function addMessage(message) {
        if (!message || !messages) return;

        var id = message.messageId ||
            (message.senderRole + ":" + message.createdAt + ":" + message.content);

        if (known[id]) return;
        known[id] = true;

        var row = document.createElement("div");
        row.className = "support-admin__message " +
            (message.senderRole === "Admin"
                ? "support-admin__message--admin"
                : "support-admin__message--customer");

        var text = document.createElement("span");
        text.textContent = message.content || "";

        var stamp = document.createElement("time");
        stamp.textContent = time(message.createdAt);

        row.appendChild(text);
        row.appendChild(stamp);
        messages.appendChild(row);
        messages.scrollTop = messages.scrollHeight;
    }

    function renderConversations() {
        var query = (search.value || "").trim().toLocaleLowerCase("vi");
        var filtered = conversations.filter(function (item) {
            var text = [
                item.customerName,
                item.phone,
                item.email,
                item.lastMessage
            ].join(" ").toLocaleLowerCase("vi");

            return !query || text.indexOf(query) >= 0;
        });

        list.innerHTML = "";
        if (total) total.textContent = String(conversations.length);

        if (!filtered.length) {
            var placeholder = document.createElement("div");
            placeholder.className = "support-admin__placeholder";
            placeholder.textContent = conversations.length
                ? "Không tìm thấy hội thoại phù hợp."
                : "Chưa có hội thoại nào.";
            list.appendChild(placeholder);
            return;
        }

        filtered.forEach(function (item) {
            var button = document.createElement("button");
            button.type = "button";
            button.className = "support-admin__conversation" +
                (item.conversationId === currentId ? " is-active" : "");

            var avatar = document.createElement("span");
            avatar.className = "support-admin__avatar";
            avatar.textContent = (item.customerName || "K")
                .trim().charAt(0).toLocaleUpperCase("vi");

            var main = document.createElement("span");
            main.className = "support-admin__conversation-main";

            var top = document.createElement("span");
            top.className = "support-admin__conversation-top";

            var name = document.createElement("strong");
            name.textContent = item.customerName || "Khách hàng";

            var stamp = document.createElement("time");
            stamp.textContent = time(item.lastMessageAt);

            top.appendChild(name);
            top.appendChild(stamp);

            var bottom = document.createElement("span");
            bottom.className = "support-admin__conversation-bottom";

            var snippet = document.createElement("span");
            snippet.textContent = item.lastMessage || "Chưa có tin nhắn";
            bottom.appendChild(snippet);

            if (item.unreadAdminCount > 0) {
                var unread = document.createElement("span");
                unread.className = "support-admin__unread";
                unread.textContent = item.unreadAdminCount > 99
                    ? "99+"
                    : String(item.unreadAdminCount);
                bottom.appendChild(unread);
            }

            main.appendChild(top);
            main.appendChild(bottom);
            button.appendChild(avatar);
            button.appendChild(main);
            button.addEventListener("click", function () {
                openConversation(item);
            });
            list.appendChild(button);
        });
    }

    function loadConversations() {
        var url = root.getAttribute("data-conversations-url");
        var query = (search.value || "").trim();
        if (query) url += "?q=" + encodeURIComponent(query);

        return request(url).then(function (data) {
            conversations = data.conversations || [];
            renderConversations();
        });
    }

    function openConversation(item) {
        currentId = item.conversationId;
        empty.hidden = true;
        active.hidden = false;
        customerName.textContent = item.customerName || "Khách hàng";
        customerContact.textContent = [item.phone, item.email]
            .filter(Boolean).join(" · ");
        customerAvatar.textContent = (item.customerName || "K")
            .trim().charAt(0).toLocaleUpperCase("vi");
        ordersLink.href = "/Admin/Orders?search=" +
            encodeURIComponent(item.phone || item.email || item.customerName || "");

        renderConversations();

        var url = root.getAttribute("data-messages-url") +
            "?conversationId=" + encodeURIComponent(item.conversationId);

        request(url).then(function (data) {
            if (currentId !== item.conversationId) return;

            setMessageList(data.messages || []);
            if (connected && proxy) {
                proxy.invoke("markAsReadByAdmin", item.conversationId)
                    .catch(function () { });
            }

            item.unreadAdminCount = 0;
            renderConversations();
            input.focus();
        }).catch(showError);
    }

    function receiveCustomer(payload) {
        if (!payload) return;

        var message = payload.message || payload;
        var item = conversations.filter(function (row) {
            return row.conversationId === payload.conversationId ||
                row.conversationId === message.conversationId;
        })[0];

        if (item) {
            item.lastMessage = message.content;
            item.lastMessageAt = message.createdAt;
            if (item.conversationId !== currentId) {
                item.unreadAdminCount = (item.unreadAdminCount || 0) + 1;
            }
            renderConversations();
        } else {
            loadConversations().catch(showError);
        }

        if (message.conversationId === currentId) {
            addMessage(message);
            if (connected && proxy) {
                proxy.invoke("markAsReadByAdmin", currentId).catch(function () { });
            }
        }
    }

    function connect() {
        request(root.getAttribute("data-ticket-url")).then(function (data) {
            if (!data.success || !data.ticket) {
                throw new Error(data.message || "Không lấy được phiên chat quản trị.");
            }

            connection = jQuery.hubConnection("/supportChatHub", {
                qs: { ticket: data.ticket }
            });
            proxy = connection.createHubProxy("supportChatHub");

            proxy.on("receiveCustomerMessage", receiveCustomer);
            proxy.on("receiveAdminMessage", function (payload) {
                if (payload && payload.message &&
                    payload.conversationId === currentId) {
                    addMessage(payload.message);
                }
            });

            proxy.on("unreadTotalUpdated", function (count) {
                var badges = document.querySelectorAll(
                    "[data-support-chat-unread]");
                count = Math.max(0, parseInt(count, 10) || 0);

                Array.prototype.forEach.call(badges, function (node) {
                    node.textContent = count > 99 ? "99+" : String(count);
                    node.hidden = count === 0;
                });
            });

            return connection.start();
        }).then(function () {
            connected = true;
            hideError();
        }).catch(showError);
    }

    search.addEventListener("input", renderConversations);

    form.addEventListener("submit", function (event) {
        event.preventDefault();

        var content = (input.value || "").trim();
        if (!content || sending || !currentId) return;

        if (!connected || !proxy) {
            showError("Đang kết nối chat, vui lòng thử lại.");
            return;
        }

        sending = true;
        var button = form.querySelector("button[type='submit']");
        if (button) button.disabled = true;

        proxy.invoke("sendMessageFromAdmin", currentId, content)
            .then(function () {
                input.value = "";
                hideError();
            })
            .catch(function (err) {
                showError(err && err.message);
            })
            .then(function () {
                sending = false;
                if (button) button.disabled = false;
                input.focus();
            });
    });

    input.addEventListener("keydown", function (event) {
        if (event.key === "Enter" && !event.shiftKey) {
            event.preventDefault();
            if (form.requestSubmit) {
                form.requestSubmit();
            } else {
                form.dispatchEvent(new Event("submit", {
                    bubbles: true,
                    cancelable: true
                }));
            }
        }
    });

    loadConversations().catch(showError);
    connect();
})();