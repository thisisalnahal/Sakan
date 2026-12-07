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