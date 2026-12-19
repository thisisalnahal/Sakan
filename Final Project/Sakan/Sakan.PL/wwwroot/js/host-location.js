(function () {
    var root = document.getElementById('hostLocation');
    if (!root || !window.SakanMaps) return;

    var key = root.getAttribute('data-key');
    var tileStyle = root.getAttribute('data-style') || 'osm-bright';
    var language = root.getAttribute('data-language') || 'en';
    var statusElement = document.getElementById('hostLocationStatus');
    var fallback = document.getElementById('mapLinkFallback');
    var searchInput = document.getElementById('placeSearch');
    var resultsList = document.getElementById('placeResults');
    var form = root.closest('form');

    // Cairo, used until the host picks a place.
    var DEFAULT_CENTER = [30.0444, 31.2357];
    var API = 'https://api.geoapify.com/v1/geocode/';

    function byId(id) { return document.getElementById(id); }

    function setStatus(text, isError) {
        if (!statusElement) return;
        statusElement.textContent = text;
        statusElement.classList.toggle('text-danger', !!isError);
    }

    function openFallback() {
        if (fallback) fallback.open = true;
    }

    // Only fills a field when the service gave a value, so something the host typed is not wiped.
    function setField(id, value) {
        var input = byId(id);
        if (!input || !value) return;
        value = String(value);
        if (input.maxLength > 0 && value.length > input.maxLength)
            value = value.substring(0, input.maxLength);
        input.value = value;
    }

    // Geoapify returns the same address fields from search and from reverse geocoding.
    function fillAddress(result) {
        if (!result) return;

        setField('Country', result.country);
        setField('Governorate', (result.state || '').replace(/\s+Governorate$/i, ''));
        setField('City', result.city || result.town || result.village || result.county);
        setField('District', result.suburb || result.district || result.neighbourhood);
        setField('Street', result.street);
        setField('BuildingNumber', result.housenumber);
        setField('PostalCode', result.postcode);
    }

    function hasPickedLocation() {
        var lat = parseFloat(byId('Latitude').value);
        var lng = parseFloat(byId('Longitude').value);
        return isFinite(lat) && isFinite(lng) && lat !== 0 && lng !== 0;
    }

    function request(url) {
        return fetch(url).then(function (response) {
            if (!response.ok) throw new Error('Request failed: ' + response.status);
            return response.json();
        });
    }

    function init(L) {
        var savedLat = parseFloat(root.getAttribute('data-lat'));
        var savedLng = parseFloat(root.getAttribute('data-lng'));
        var hasSaved = isFinite(savedLat) && isFinite(savedLng) && savedLat !== 0 && savedLng !== 0;
        var start = hasSaved ? [savedLat, savedLng] : DEFAULT_CENTER;

        var map = L.map(byId('hostMap'), {
            center: start,
            zoom: hasSaved ? 17 : 11,
            scrollWheelZoom: false
        });

        var tiles = window.SakanMaps.tileLayer(L, key, tileStyle).addTo(map);

        var tileErrors = 0;
        tiles.on('tileerror', function () {
            tileErrors++;
            if (tileErrors === 3) {
                setStatus('The map tiles could not be loaded. Check the Geoapify key and its allowed origins, or paste a link instead.', true);
                openFallback();
            }
        });

        var marker = L.marker(start, { draggable: true, title: 'Drag to the exact entrance' });
        if (hasSaved) marker.addTo(map);

        function writePoint(lat, lng, placeId) {
            byId('Latitude').value = lat.toFixed(6);
            byId('Longitude').value = lng.toFixed(6);
            byId('PlaceId').value = placeId || '';
            setStatus('Location set (' + lat.toFixed(6) + ', ' + lng.toFixed(6) + '). Drag the pin to adjust the exact entrance.', false);
        }

        // Clicking the map or dragging the pin changes the point and refreshes the address.
        function movePoint(lat, lng) {
            marker.setLatLng([lat, lng]);
            if (!map.hasLayer(marker)) marker.addTo(map);
            writePoint(lat, lng, '');

            request(API + 'reverse?lat=' + lat + '&lon=' + lng + '&lang=' + encodeURIComponent(language)
                + '&format=json&apiKey=' + encodeURIComponent(key)).then(function (data) {
                var result = data && data.results && data.results[0];
                if (!result) return;
                byId('PlaceId').value = result.place_id || '';
                fillAddress(result);
            }).catch(function () {
                setStatus('Location set. The address could not be filled in, please check it below.', false);
            });
        }

        marker.on('dragend', function () {
            var p = marker.getLatLng();
            movePoint(p.lat, p.lng);
        });

        map.on('click', function (event) {
            movePoint(event.latlng.lat, event.latlng.lng);
        });

        initSearch(map, marker, writePoint);
    }

    // Address search. The public Nominatim server forbids search-as-you-type; Geoapify allows it.
    function initSearch(map, marker, writePoint) {
        if (!searchInput || !resultsList) return;

        var timer = null;
        var requestId = 0;
        var results = [];
        var active = -1;

        function closeList() {
            resultsList.hidden = true;
            resultsList.innerHTML = '';
            searchInput.setAttribute('aria-expanded', 'false');
            active = -1;
        }

        function highlight(index) {
            var items = resultsList.children;
            for (var i = 0; i < items.length; i++)
                items[i].classList.toggle('active', i === index);
            active = index;
        }

        function choose(result) {
            closeList();
            searchInput.value = result.formatted || '';

            var lat = parseFloat(result.lat);
            var lng = parseFloat(result.lon);
            if (!isFinite(lat) || !isFinite(lng)) return;

            marker.setLatLng([lat, lng]);
            if (!map.hasLayer(marker)) marker.addTo(map);

            var precise = result.result_type === 'building' || result.result_type === 'amenity' || result.result_type === 'street';
            map.setView([lat, lng], precise ? 17 : 14);

            writePoint(lat, lng, result.place_id);
            fillAddress(result);
        }

        function render(items) {
            results = items;
            resultsList.innerHTML = '';

            if (!items.length) {
                var empty = document.createElement('li');
                empty.className = 'list-group-item text-muted small';
                empty.textContent = 'No matching place. Try another search or click the map.';
                resultsList.appendChild(empty);
            }

            items.forEach(function (result, index) {
                var item = document.createElement('li');
                item.className = 'list-group-item list-group-item-action';
                item.setAttribute('role', 'option');
                item.style.cursor = 'pointer';
                item.textContent = result.formatted || '';
                // mousedown fires before the input loses focus, so the click is not lost.
                item.addEventListener('mousedown', function (event) {
                    event.preventDefault();
                    choose(results[index]);
                });
                resultsList.appendChild(item);
            });

            resultsList.hidden = false;
            searchInput.setAttribute('aria-expanded', 'true');
            active = -1;
        }

        function search(text) {
            var id = ++requestId;
            var url = API + 'autocomplete?text=' + encodeURIComponent(text)
                + '&filter=countrycode:eg&lang=' + encodeURIComponent(language)
                + '&limit=6&format=json&apiKey=' + encodeURIComponent(key);

            request(url).then(function (data) {
                if (id !== requestId) return; // a newer search is already running
                render((data && data.results) || []);
            }).catch(function () {
                if (id !== requestId) return;
                closeList();
                setStatus('Address search is not available right now. Click the map to set the location.', true);
            });
        }

        searchInput.addEventListener('input', function () {
            clearTimeout(timer);
            var text = searchInput.value.trim();
            if (text.length < 3) {
                closeList();
                return;
            }
            timer = setTimeout(function () { search(text); }, 350);
        });

        searchInput.addEventListener('keydown', function (event) {
            var count = resultsList.children.length;

            if (event.key === 'Enter') {
                // Enter picks a suggestion; it must never submit the whole property form.
                event.preventDefault();
                if (active >= 0 && results[active]) choose(results[active]);
                else if (results.length === 1) choose(results[0]);
            } else if (event.key === 'ArrowDown' && count) {
                event.preventDefault();
                highlight(Math.min(active + 1, results.length - 1));
            } else if (event.key === 'ArrowUp' && count) {
                event.preventDefault();
                highlight(Math.max(active - 1, 0));
            } else if (event.key === 'Escape') {
                closeList();
            }
        });

        searchInput.addEventListener('blur', function () {
            setTimeout(closeList, 150);
        });
    }

    if (form) {
        form.addEventListener('submit', function (event) {
            var link = byId('MapLink');
            var usingLink = link && link.value.trim() !== '';
            if (!hasPickedLocation() && !usingLink) {
                event.preventDefault();
                setStatus('Pick the property\'s location on the map before saving.', true);
                root.scrollIntoView({ behavior: 'smooth', block: 'center' });
            }
        });
    }

    window.SakanMaps.loadLeaflet().then(init).catch(function () {
        setStatus('The map could not be loaded. You can paste a Google Maps link instead.', true);
        openFallback();
    });
})();
