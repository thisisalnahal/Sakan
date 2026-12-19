// Shared by the host location form and the guest location card.
// Loads Leaflet on demand (pinned version, with integrity hashes) and builds the Geoapify tile layer,
// so a page that never shows a map never downloads the map library.
window.SakanMaps = (function () {
    var LEAFLET_CSS = {
        href: 'https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/leaflet.css',
        integrity: 'sha384-sHL9NAb7lN7rfvG5lfHpm643Xkcjzp4jFvuavGOndn6pjVqS6ny56CAt3nsEVT4H'
    };
    var LEAFLET_JS = {
        src: 'https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/leaflet.js',
        integrity: 'sha384-cxOPjt7s7Iz04uaHJceBmS+qpjv2JkIHNVcuOrM+YHwZOmJGBXI00mdUXEq65HTH'
    };

    // Required by Geoapify's and OpenStreetMap's terms: it must stay visible on every map.
    var ATTRIBUTION = 'Powered by <a href="https://www.geoapify.com/" target="_blank" rel="noopener">Geoapify</a>'
        + ' | &copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap</a> contributors';

    var pending = null;

    function loadLeaflet() {
        if (window.L && window.L.map)
            return Promise.resolve(window.L);

        if (pending)
            return pending;

        pending = new Promise(function (resolve, reject) {
            var css = document.createElement('link');
            css.rel = 'stylesheet';
            css.href = LEAFLET_CSS.href;
            css.integrity = LEAFLET_CSS.integrity;
            css.crossOrigin = 'anonymous';

            var cssLoaded = new Promise(function (ok, fail) {
                css.onload = ok;
                css.onerror = fail;
            });

            var script = document.createElement('script');
            script.src = LEAFLET_JS.src;
            script.integrity = LEAFLET_JS.integrity;
            script.crossOrigin = 'anonymous';
            script.async = true;

            var scriptLoaded = new Promise(function (ok, fail) {
                script.onload = ok;
                script.onerror = fail;
            });

            document.head.appendChild(css);
            document.head.appendChild(script);

            Promise.all([cssLoaded, scriptLoaded]).then(function () {
                resolve(window.L);
            }).catch(function () {
                pending = null;
                reject(new Error('Leaflet could not be loaded.'));
            });
        });

        return pending;
    }

    function tileLayer(L, key, style) {
        var retina = L.Browser.retina ? '@2x' : '';
        return L.tileLayer(
            'https://maps.geoapify.com/v1/tile/' + encodeURIComponent(style || 'osm-bright')
            + '/{z}/{x}/{y}' + retina + '.png?apiKey=' + encodeURIComponent(key),
            { maxZoom: 19, attribution: ATTRIBUTION });
    }

    return { loadLeaflet: loadLeaflet, tileLayer: tileLayer };
})();
