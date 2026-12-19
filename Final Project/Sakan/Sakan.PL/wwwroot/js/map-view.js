// Read-only location map on the listing page and on the confirmed-booking page.
// Before a booking it draws a circle around the softened point, after it a pin on the exact point.
// A map only loads when it scrolls near the screen: every tile counts against the daily quota.
(function () {
    if (window.__sakanMapViewLoaded || !window.SakanMaps) return;
    window.__sakanMapViewLoaded = true;

    function start(element) {
        if (element.getAttribute('data-ready')) return;
        element.setAttribute('data-ready', '1');

        var lat = parseFloat(element.getAttribute('data-lat'));
        var lng = parseFloat(element.getAttribute('data-lng'));
        var zoom = parseInt(element.getAttribute('data-zoom'), 10) || 14;
        var approximate = element.getAttribute('data-approx') === 'true';
        var radius = parseInt(element.getAttribute('data-radius'), 10) || 800;
        var key = element.getAttribute('data-key');
        var style = element.getAttribute('data-style');

        if (!isFinite(lat) || !isFinite(lng) || !key) return;

        window.SakanMaps.loadLeaflet().then(function (L) {
            var map = L.map(element, {
                center: [lat, lng],
                zoom: zoom,
                // The wheel stays free to scroll the page; the +/- buttons and pinch still zoom.
                scrollWheelZoom: false
            });

            window.SakanMaps.tileLayer(L, key, style).addTo(map);

            if (approximate) {
                L.circle([lat, lng], { radius: radius, weight: 2, fillOpacity: 0.15 }).addTo(map);
            } else {
                L.marker([lat, lng], { keyboard: false }).addTo(map);
            }
        }).catch(function () {
            // The area text under the map stays visible.
        });
    }

    var elements = document.querySelectorAll('[data-sakan-map]');

    if (!('IntersectionObserver' in window)) {
        Array.prototype.forEach.call(elements, start);
        return;
    }

    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (!entry.isIntersecting) return;
            observer.unobserve(entry.target);
            start(entry.target);
        });
    }, { rootMargin: '200px' });

    Array.prototype.forEach.call(elements, function (element) {
        observer.observe(element);
    });
})();
