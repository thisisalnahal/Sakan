// One SignalR connection for the whole app, shared by the navbar badge, the inbox and the thread page.
(function () {
    if (!window.signalR) {
        return;
    }

    var handlers = {};
    var watchedBookings = [];
    var refreshTimer = null;

    var connection = new signalR.HubConnectionBuilder()
        .withUrl("/chatHub")
        .withAutomaticReconnect()
        .build();

    function on(event, handler) {
        handlers[event] = handlers[event] || [];
        handlers[event].push(handler);
    }

    function raise(event, payload) {
        (handlers[event] || []).forEach(function (handler) {
            try {
                handler(payload);
            } catch (e) {
            }
        });
    }

    function setUnread(count) {
        var box = document.getElementById("navUnread");
        if (!box) {
            return;
        }

        var number = parseInt(count, 10) || 0;
        box.innerHTML = number > 0
            ? '<span class="badge rounded-pill bg-danger" aria-label="' + number + ' unread messages">'
            + (number > 99 ? "99+" : number) + "</span>"
            : "";
    }

    function refresh() {
        if (refreshTimer) {
            return;
        }

        refreshTimer = window.setTimeout(function () {
            refreshTimer = null;

            fetch("/Messages/Summary", { headers: { "X-Requested-With": "XMLHttpRequest" } })
                .then(function (response) { return response.ok ? response.json() : null; })
                .then(function (summary) {
                    if (!summary) {
                        return;
                    }

                    setUnread(summary.unreadCount);
                    raise("Summary", summary);
                })
                .catch(function () { });
        }, 250);
    }

    function joinBookings() {
        watchedBookings.forEach(function (bookingId) {
            connection.invoke("JoinBooking", bookingId).catch(function () { });
        });
    }

    function watch(bookingId) {
        if (watchedBookings.indexOf(bookingId) === -1) {
            watchedBookings.push(bookingId);
        }

        return connection.invoke("JoinBooking", bookingId).catch(function () { });
    }

    connection.on("NewMessage", function (bookingId) {
        raise("NewMessage", bookingId);
    });

    connection.on("InboxChanged", function () {
        refresh();
    });

    connection.onreconnected(function () {
        joinBookings();
        refresh();
        raise("Reconnected");
    });

    window.sakanLive = {
        on: on,
        watch: watch,
        refresh: refresh,
        setUnread: setUnread
    };

    connection.start()
        .then(joinBookings)
        .catch(function () { });
})();