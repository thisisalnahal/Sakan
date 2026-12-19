// One live connection per page for messages, shared by the navbar badge, the bell, the inbox and
// the open thread.
// The thread joins its booking's group; the server sends one user's counters to that user only.
// On a dropped connection the connection reconnects, rejoins the groups it had joined and resyncs
// the counters, so nothing that arrived in between is lost. The state of the connection is shown in
// one quiet line instead of failing silently.
(function () {
    if (!window.signalR)
        return;

    var RETRY_MS = 5000;

    // ---- the connection state line ----------------------------------------
    var stateLine = null;

    function stateHost() {
        if (stateLine && document.body.contains(stateLine))
            return stateLine;

        stateLine = document.createElement("div");
        stateLine.id = "skChatState";
        stateLine.className = "sk-chat-state";
        stateLine.setAttribute("role", "status");
        stateLine.setAttribute("aria-live", "polite");
        stateLine.hidden = true;
        document.body.appendChild(stateLine);
        return stateLine;
    }

    function showState(text) {
        var line = stateHost();
        if (!text) {
            line.textContent = "";
            line.hidden = true;
            return;
        }

        line.textContent = text;
        line.hidden = false;
    }

    function setDocumentState(value) {
        if (document.documentElement)
            document.documentElement.setAttribute("data-chat-state", value);
    }

    // ---- badges ------------------------------------------------------------
    function number(value) {
        var parsed = parseInt(value, 10);
        return isNaN(parsed) || parsed < 0 ? 0 : parsed;
    }

    function setMessagesBadge(count) {
        var badge = document.getElementById("skMsgBadge");
        var n = number(count);

        if (badge) {
            badge.textContent = n > 99 ? "99+" : String(n);
            badge.setAttribute("data-count", String(n));
            badge.setAttribute("aria-label", n + (n === 1 ? " unread message" : " unread messages"));

            if (n > 0)
                badge.removeAttribute("hidden");
            else
                badge.setAttribute("hidden", "hidden");
        }

        return n;
    }

    function setBellBadge(count) {
        var n = number(count);

        // notifications.js owns the bell; it is on every signed-in page, so use its own update.
        if (window.skNotifications && typeof window.skNotifications.setBadge === "function") {
            window.skNotifications.setBadge(n);
            return;
        }

        // It did not load: keep the bell's badge right anyway.
        var badge = document.getElementById("skNotifBadge");
        if (!badge)
            return;

        badge.setAttribute("data-count", String(n));
        badge.textContent = n > 99 ? "99+" : String(n);
        badge.setAttribute("aria-label", n + (n === 1 ? " unread notification" : " unread notifications"));

        if (n > 0)
            badge.removeAttribute("hidden");
        else
            badge.setAttribute("hidden", "hidden");
    }

    // ---- inbox rows --------------------------------------------------------
    function inboxRow(bookingId) {
        var inbox = document.getElementById("skInbox");
        if (!inbox)
            return null;

        return inbox.querySelector('[data-booking-id="' + bookingId + '"]');
    }

    function updateInboxRow(update) {
        if (!update)
            return false;

        var row = inboxRow(update.bookingId);
        if (!row)
            return false;

        var time = row.querySelector('[data-sk="time"]');
        if (time)
            time.textContent = update.lastMessageAtDisplay || "";

        var last = row.querySelector('[data-sk="last"]');
        if (last)
            last.textContent = update.lastMessage || "";

        var unread = row.querySelector('[data-sk="unread"]');
        var count = number(update.conversationUnread);
        if (unread) {
            unread.textContent = String(count);
            unread.setAttribute("aria-label", count + (count === 1 ? " unread message" : " unread messages"));

            if (count > 0)
                unread.removeAttribute("hidden");
            else
                unread.setAttribute("hidden", "hidden");
        }

        // A conversation that just received something belongs at the top of the list.
        if (count > 0 && row.parentNode && row.parentNode.firstElementChild !== row)
            row.parentNode.insertBefore(row, row.parentNode.firstElementChild);

        return true;
    }

    // ---- applying what the server sends ------------------------------------
    function applyUpdate(update) {
        if (!update)
            return;

        if (typeof update.totalUnread === "number")
            setMessagesBadge(update.totalUnread);

        if (typeof update.bellUnread === "number")
            setBellBadge(update.bellUnread);

        updateInboxRow(update);
        document.dispatchEvent(new CustomEvent("sk:conversation", { detail: update }));
    }

    function applyCounters(counters) {
        if (!counters)
            return;

        if (typeof counters.totalUnread === "number")
            setMessagesBadge(counters.totalUnread);

        if (typeof counters.bellUnread === "number")
            setBellBadge(counters.bellUnread);

        (counters.conversations || []).forEach(updateInboxRow);
        document.dispatchEvent(new CustomEvent("sk:counters", { detail: counters }));
    }

    // Everything that changed while the connection was down: one request, then the badges and the
    // inbox rows are the server's own numbers again.
    function refreshCounters() {
        return fetch("/Messages/Counters", {
            headers: { "X-Requested-With": "XMLHttpRequest" },
            credentials: "same-origin"
        })
            .then(function (response) { return response.ok ? response.json() : null; })
            .then(function (data) {
                if (data)
                    applyCounters(data);

                return data;
            })
            .catch(function () { return null; });
    }

    // ---- the connection ----------------------------------------------------
    var joined = [];
    var retry = null;

    var connection = new signalR.HubConnectionBuilder()
        .withUrl("/chatHub")
        .withAutomaticReconnect([0, 2000, 5000, 10000, 20000])
        .build();

    connection.on("MessageReceived", function (message) {
        document.dispatchEvent(new CustomEvent("sk:message", { detail: message }));
    });

    connection.on("ConversationUpdated", applyUpdate);

    connection.on("UserTyping", function (bookingId) {
        document.dispatchEvent(new CustomEvent("sk:typing", { detail: { bookingId: bookingId } }));
    });


    function invokeJoin(id) {
        return connection.invoke("JoinBooking", id)
            .then(function (allowed) { return allowed !== false; })
            .catch(function () { return false; });
    }

    // Remembered even while the connection is down, so the group is joined again on reconnect.
    function join(bookingId) {
        var id = parseInt(bookingId, 10) || 0;
        if (!id)
            return Promise.resolve(false);

        if (joined.indexOf(id) < 0)
            joined.push(id);

        if (connection.state !== signalR.HubConnectionState.Connected)
            return Promise.resolve(false);

        return invokeJoin(id);
    }

    function rejoinAll() {
        joined.forEach(function (id) { invokeJoin(id); });
    }

    function start() {
        return connection.start()
            .then(function () {
                showState("");
                setDocumentState("connected");
                rejoinAll();
                document.dispatchEvent(new CustomEvent("sk:chat-connected"));
            })
            .catch(function () {
                // The first start can fail before the network is up. Keep trying, and say so.
                setDocumentState("offline");
                showState("Live updates are offline. Messages still send.");
                scheduleRetry();
            });
    }

    function scheduleRetry() {
        if (retry)
            return;

        retry = setTimeout(function () {
            retry = null;
            start();
        }, RETRY_MS);
    }

    connection.onreconnecting(function () {
        setDocumentState("reconnecting");
        showState("Reconnecting… live updates are paused.");
        document.dispatchEvent(new CustomEvent("sk:chat-reconnecting"));
    });

    connection.onreconnected(function () {
        showState("");
        setDocumentState("connected");
        rejoinAll();
        refreshCounters();
        document.dispatchEvent(new CustomEvent("sk:chat-reconnected"));
    });

    connection.onclose(function () {
        // Automatic reconnect gave up. Say so, then keep trying from scratch.
        setDocumentState("closed");
        showState("Live updates are offline. Messages still send.");
        document.dispatchEvent(new CustomEvent("sk:chat-closed"));
        scheduleRetry();
    });

    window.skChat = {
        connection: connection,
        join: join,
        typing: function (bookingId) {
            var id = parseInt(bookingId, 10) || 0;
            if (!id) return;
            if (connection.state !== signalR.HubConnectionState.Connected) return;
            connection.invoke("Typing", id).catch(function () { });
        },
        refreshCounters: refreshCounters,
        setMessagesBadge: setMessagesBadge,
        state: function () { return document.documentElement.getAttribute("data-chat-state"); },
        isConnected: function () { return connection.state === signalR.HubConnectionState.Connected; }
    };

    start();
})();
