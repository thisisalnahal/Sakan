// One submit handler: confirm first, then show the loading state.
document.addEventListener('submit', function (e) {
    var form = e.target;
    var submitter = e.submitter || null;
    var message = form.getAttribute('data-sk-confirm') || (submitter && submitter.getAttribute('data-sk-confirm'));

    if (message && !window.confirm(message)) {
        e.preventDefault();
        return;
    }

    if (e.defaultPrevented || form.hasAttribute('data-sk-no-loading'))
        return;

    var button = submitter || form.querySelector('button[type="submit"]');
    if (!button || button.tagName !== 'BUTTON')
        return;

    setTimeout(function () {
        button.classList.add('is-loading');
        button.disabled = true;
    }, 0);
});

window.addEventListener('pageshow', function (e) {
    if (!e.persisted)
        return;

    document.querySelectorAll('.btn.is-loading').forEach(function (button) {
        button.classList.remove('is-loading');
        button.disabled = false;
    });
});

setTimeout(function () {
    document.querySelectorAll('.alert-dismissible').forEach(function (alert) {
        bootstrap.Alert.getOrCreateInstance(alert).close();
    });
}, 6000);

(function () {
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches)
        return;

    document.querySelectorAll('.sk-stat-value').forEach(function (el) {
        var text = el.textContent.trim();
        if (!/^\d+$/.test(text))
            return;

        var target = parseInt(text, 10);
        if (target < 2)
            return;

        var start = null;
        var duration = 700;

        function step(timestamp) {
            if (start === null)
                start = timestamp;

            var progress = Math.min((timestamp - start) / duration, 1);
            var eased = 1 - Math.pow(1 - progress, 3);
            el.textContent = Math.round(target * eased).toLocaleString('en-US');

            if (progress < 1)
                requestAnimationFrame(step);
        }

        el.textContent = '0';
        requestAnimationFrame(step);
    });
})();

// Tables: the same container and the same alignment everywhere, whatever each page wrote.
(function () {
    var MONEY = /^[+-]?\d{1,3}(,\d{3})*(\.\d+)?\s?(EGP|USD|%)$|^[+-]?\d{1,3}(,\d{3})*\.\d{2}$/;
    var ALIGN_CLASSES = ['text-start', 'text-center', 'text-end', 'text-left', 'text-right'];

    function squash(text) {
        return text.replace(/\s+/g, '');
    }

    function isActionCell(cell) {
        if (!cell.querySelector('.btn'))
            return false;

        var controls = cell.querySelectorAll('a, button');
        var controlText = Array.prototype.map.call(controls, function (control) { return control.textContent; }).join('');
        return squash(cell.textContent) === squash(controlText);
    }

    function isStatusCell(cell) {
        var pills = cell.querySelectorAll('.sk-status, .badge');
        if (!pills.length)
            return false;

        var pillText = Array.prototype.map.call(pills, function (pill) { return pill.textContent; }).join('');
        return squash(cell.textContent) === squash(pillText);
    }

    document.querySelectorAll('table.table').forEach(function (table) {
        var wrap = table.closest('.table-responsive');
        if (!wrap) {
            wrap = document.createElement('div');
            wrap.className = 'table-responsive';
            table.parentNode.insertBefore(wrap, table);
            wrap.appendChild(table);
        }
        if (!wrap.closest('.card'))
            wrap.classList.add('sk-table-wrap');

        table.querySelectorAll('th, td').forEach(function (cell) {
            ALIGN_CLASSES.forEach(function (name) { cell.classList.remove(name); });
        });

        var body = table.tBodies[0];
        if (!body || body.rows.length === 0)
            return;

        var head = table.tHead ? table.tHead.rows[table.tHead.rows.length - 1] : null;
        var columns = body.rows[0].cells.length;
        var rows = Array.prototype.filter.call(body.rows, function (row) { return row.cells.length === columns; });
        if (!rows.length)
            return;

        for (var i = 0; i < columns; i++) {
            var cells = rows.map(function (row) { return row.cells[i]; });
            var filled = cells.filter(function (cell) { return squash(cell.textContent) !== ''; });
            if (!filled.length)
                continue;

            var type = null;
            if (filled.every(isActionCell))
                type = 'sk-actions';
            else if (filled.every(isStatusCell))
                type = 'sk-center';
            else if (filled.every(function (cell) { return MONEY.test(cell.textContent.trim()); }))
                type = 'sk-num';

            if (!type)
                continue;

            cells.forEach(function (cell) { cell.classList.add(type); });
            if (head && head.cells[i])
                head.cells[i].classList.add(type);
        }
    });
})();
