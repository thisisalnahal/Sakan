// Confirm before dangerous actions: add data-sk-confirm="Are you sure?" to a form or to a submit button.
document.addEventListener('submit', function (e) {
    var message = e.target.getAttribute('data-sk-confirm')
        || (e.submitter && e.submitter.getAttribute('data-sk-confirm'));

    if (message && !window.confirm(message)) {
        e.preventDefault();
    }
});

// Success and error messages close by themselves after 6 seconds.
setTimeout(function () {
    document.querySelectorAll('.alert-dismissible').forEach(function (alert) {
        bootstrap.Alert.getOrCreateInstance(alert).close();
    });
}, 6000);