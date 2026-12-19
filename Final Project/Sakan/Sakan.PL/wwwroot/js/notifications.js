// Live notifications: the navbar bell, the unread badge and the pop-up toast.
// The server pushes through SignalR (/notificationHub); the bell list itself comes from /Notifications/Recent.
(function () {
    var root = document.getElementById('skNotif');
    if (!root)
        return;

    var badge = document.getElementById('skNotifBadge');
    var list = document.getElementById('skNotifList');
    var readAll = document.getElementById('skNotifReadAll');
    var tokenInput = document.querySelector('#skNotifToken input[name="__RequestVerificationToken"]');

    var ICONS = {
        BookingRequested: ['bi-calendar-plus', 'info'],
        BookingConfirmed: ['bi-calendar-check', 'success'],
        BookingRejected: ['bi-calendar-x', 'danger'],
        BookingCancelled: ['bi-calendar-x', 'danger'],
        BookingExpired: ['bi-hourglass-bottom', 'warning'],
        StayStarted: ['bi-door-open', 'info'],
        StayCompleted: ['bi-patch-check', 'success'],
        PaymentCaptured: ['bi-cash-coin', 'success'],
        InstallmentDue: ['bi-alarm', 'warning'],
        InstallmentPaid: ['bi-cash-stack', 'success'],
        PaymentFailed: ['bi-exclamation-octagon', 'danger'],
        RefundIssued: ['bi-arrow-counterclockwise', 'info'],
        PayoutReleased: ['bi-bank', 'success'],
        DepositReleased: ['bi-shield-check', 'success'],
        PenaltyIssued: ['bi-exclamation-triangle', 'danger'],
        DisputeOpened: ['bi-flag', 'warning'],
        DisputeResolved: ['bi-hammer', 'info'],
        VerificationApproved: ['bi-patch-check', 'success'],
        VerificationRejected: ['bi-patch-exclamation', 'danger'],
        ReviewReceived: ['bi-star', 'info'],
        VerificationRequested: ['bi-person-vcard', 'warning'],
        PropertyPendingApproval: ['bi-building-check', 'warning'],
        PropertyApproved: ['bi-building-check', 'success'],
        PropertyRejected: ['bi-building-x', 'danger'],
        NewMessage: ['bi-chat-dots', 'info'],
        General: ['bi-bell', 'info']
    };

    function escapeHtml(text) {
        var div = document.createElement('div');
        div.textContent = text == null ? '' : text;
        return div.innerHTML;
    }

    function timeAgo(iso) {
        var seconds = Math.max(0, Math.floor((Date.now() - new Date(iso).getTime()) / 1000));
        if (seconds < 45) return 'just now';
        var minutes = Math.round(seconds / 60);
        if (minutes < 60) return minutes + ' min ago';
        var hours = Math.round(minutes / 60);
        if (hours < 24) return hours + ' h ago';
        var days = Math.round(hours / 24);
        if (days < 7) return days + ' d ago';
        return new Date(iso).toLocaleDateString();
    }

    function setBadge(count) {
        if (!badge)
            return;
        badge.dataset.count = count;
        badge.textContent = count > 99 ? '99+' : String(count);
        badge.setAttribute('aria-label', count + (count === 1 ? ' unread notification' : ' unread notifications'));
        badge.hidden = count <= 0;
    }

    function currentCount() {
        return parseInt(badge && badge.dataset.count || '0', 10) || 0;
    }

    function itemHtml(n) {
        var icon = ICONS[n.type] || ICONS.General;
        return '<a class="sk-notif-item' + (n.isRead ? '' : ' is-unread') + '" href="/Notifications/Open/' + n.id + '" data-id="' + n.id + '">' +
            '<span class="sk-notif-icon is-' + icon[1] + '"><i class="bi ' + icon[0] + '"></i></span>' +
            '<span class="sk-notif-body">' +
            '<span class="sk-notif-title">' + escapeHtml(n.title) + '</span>' +
            '<span class="sk-notif-text">' + escapeHtml(n.message) + '</span>' +
            '<span class="sk-notif-time">' + escapeHtml(timeAgo(n.createdAt)) + '</span>' +
            '</span></a>';
    }

    function renderList(items) {
        if (!list)
            return;
        if (!items || items.length === 0) {
            list.innerHTML = '<div class="sk-notif-empty">You are all caught up.</div>';
            return;
        }
        list.innerHTML = items.map(itemHtml).join('');
    }

    function load() {
        return fetch('/Notifications/Recent', { headers: { 'X-Requested-With': 'XMLHttpRequest' } })
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (data) {
                if (!data)
                    return;
                setBadge(data.unread);
                renderList(data.items);
            })
            .catch(function () { });
    }

    function post(url) {
        var headers = { 'X-Requested-With': 'XMLHttpRequest' };
        if (tokenInput)
            headers['RequestVerificationToken'] = tokenInput.value;
        return fetch(url, { method: 'POST', headers: headers });
    }

    // ---- toast -------------------------------------------------------------
    function toastHost() {
        var host = document.getElementById('skToastHost');
        if (!host) {
            host = document.createElement('div');
            host.id = 'skToastHost';
            host.className = 'sk-toast-host';
            host.setAttribute('aria-live', 'polite');
            document.body.appendChild(host);
        }
        return host;
    }

    function showToast(n) {
        var icon = ICONS[n.type] || ICONS.General;
        var toast = document.createElement('a');
        toast.className = 'sk-toast';
        toast.href = '/Notifications/Open/' + n.id;
        toast.innerHTML =
            '<span class="sk-notif-icon is-' + icon[1] + '"><i class="bi ' + icon[0] + '"></i></span>' +
            '<span class="sk-notif-body">' +
            '<span class="sk-notif-title">' + escapeHtml(n.title) + '</span>' +
            '<span class="sk-notif-text">' + escapeHtml(n.message) + '</span>' +
            '</span>';

        var host = toastHost();
        host.appendChild(toast);
        requestAnimationFrame(function () { toast.classList.add('is-visible'); });

        setTimeout(function () {
            toast.classList.remove('is-visible');
            setTimeout(function () { toast.remove(); }, 300);
        }, 6000);
    }

    // ---- events ------------------------------------------------------------
    root.addEventListener('show.bs.dropdown', load);

    if (readAll) {
        readAll.addEventListener('click', function () {
            post('/Notifications/MarkAllRead').then(function () {
                setBadge(0);
                load();
            }).catch(function () { });
        });
    }

    // ---- SignalR -----------------------------------------------------------
    if (window.signalR) {
        var connection = new signalR.HubConnectionBuilder()
            .withUrl('/notificationHub')
            .withAutomaticReconnect()
            .build();

        connection.on('ReceiveNotification', function (notification, unreadCount) {
            setBadge(typeof unreadCount === 'number' ? unreadCount : currentCount() + 1);

            // The reader is already on that conversation: the message itself is the notification.
            var onThatThread = notification && notification.link &&
                window.location.pathname.toLowerCase().indexOf(String(notification.link).toLowerCase()) === 0;

            if (!onThatThread)
                showToast(notification);


            // If the bell is open, show the new item at the top right away.
            if (list && list.closest('.dropdown-menu').classList.contains('show')) {
                load();
            }

            document.dispatchEvent(new CustomEvent('sk:notification', { detail: notification }));
        });

        // Anything that arrived while the connection was down is picked up on reconnect.
        connection.onreconnected(load);

        connection.start().catch(function () { });
    }

    // The chat script keeps the bell in step with the message counters (a thread that is opened
    // marks its notification read), so the count and the list can be refreshed from outside.
    window.skNotifications = {
        setBadge: setBadge,
        count: currentCount,
        refresh: load
    };
})();
