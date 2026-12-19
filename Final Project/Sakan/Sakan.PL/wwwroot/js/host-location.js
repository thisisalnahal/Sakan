(function () {
    var root = document.getElementById('hostLocation');
    if (!root) return;

    var key = root.getAttribute('data-key');
    var mapId = root.getAttribute('data-map-id') || 'DEMO_MAP_ID';
    var language = root.getAttribute('data-language') || 'en';
    var statusElement = document.getElementById('hostLocationStatus');
    var fallback = document.getElementById('mapLinkFallback');
    var form = root.closest('form');

    // Cairo, used until the host picks a place.
    var DEFAULT_CENTER = { lat: 30.0444, lng: 31.2357 };

    function byId(id) { return document.getElementById(id); }

    function setStatus(text, isError) {
        if (!statusElement) return;
        statusElement.textContent = text;
        statusElement.classList.toggle('text-danger', !!isError);
    }

    function openFallback() {
        if (fallback) fallback.open = true;
    }

    // Google calls this when the key is rejected (wrong key, referrer not allowed, API not enabled).
    window.gm_authFailure = function () {
        setStatus('Google Maps rejected the API key. Check the key and its referrer restrictions, or use a link instead.', true);
        openFallback();
    };

    function loadGoogleMaps() {
        return new Promise(function (resolve, reject) {
            if (window.google && window.google.maps && window.google.maps.importLibrary) {
                resolve();
                return;
            }

            window.__sakanMapsReady = resolve;

            var script = document.createElement('script');
            script.src = 'https://maps.googleapis.com/maps/api/js?key=' + encodeURIComponent(key)
                + '&v=weekly&loading=async&language=' + encodeURIComponent(language)
                + '&region=EG&callback=__sakanMapsReady';
            script.async = true;
            script.onerror = function () { reject(new Error('Google Maps could not be loaded.')); };
            document.head.appendChild(script);
        });
    }

    // Place (new) and Geocoder return the same data with different property names.
    function fromPlace(components) {
        return (components || []).map(function (c) {
            return { text: c.longText, types: c.types || [] };
        });
    }

    function fromGeocoder(components) {
        return (components || []).map(function (c) {
            return { text: c.long_name, types: c.types || [] };
        });
    }

    function pick(components, types) {
        for (var t = 0; t < types.length; t++) {
            for (var i = 0; i < components.length; i++) {
                if (components[i].types.indexOf(types[t]) >= 0 && components[i].text)
                    return components[i].text;
            }
        }
        return '';
    }

    // Only fills a field when Google gave a value, so something the host typed is not wiped.
    function setField(id, value) {
        var input = byId(id);
        if (!input || !value) return;
        if (input.maxLength > 0 && value.length > input.maxLength)
            value = value.substring(0, input.maxLength);
        input.value = value;
    }

    function fillAddress(components) {
        if (!components.length) return;

        setField('Country', pick(components, ['country']));
        setField('Governorate', pick(components, ['administrative_area_level_1']).replace(/\s+Governorate$/i, ''));
        setField('City', pick(components, ['locality', 'administrative_area_level_2', 'sublocality_level_1']));
        setField('District', pick(components, ['sublocality_level_1', 'sublocality', 'neighborhood']));
        setField('Street', pick(components, ['route']));
        setField('BuildingNumber', pick(components, ['street_number']));
        setField('PostalCode', pick(components, ['postal_code']));
    }

    function hasPickedLocation() {
        var lat = parseFloat(byId('Latitude').value);
        var lng = parseFloat(byId('Longitude').value);
        return isFinite(lat) && isFinite(lng) && lat !== 0 && lng !== 0;
    }

    async function init() {
        await loadGoogleMaps();

        var mapsLibrary = await google.maps.importLibrary('maps');
        var markerLibrary = await google.maps.importLibrary('marker');
        var placesLibrary = await google.maps.importLibrary('places');
        var geocodingLibrary = await google.maps.importLibrary('geocoding');

        var savedLat = parseFloat(root.getAttribute('data-lat'));
        var savedLng = parseFloat(root.getAttribute('data-lng'));
        var hasSaved = isFinite(savedLat) && isFinite(savedLng) && savedLat !== 0 && savedLng !== 0;
        var start = hasSaved ? { lat: savedLat, lng: savedLng } : DEFAULT_CENTER;

        var map = new mapsLibrary.Map(byId('hostMap'), {
            center: start,
            zoom: hasSaved ? 17 : 11,
            mapId: mapId,
            mapTypeControl: false,
            streetViewControl: false,
            fullscreenControl: false
        });

        var marker = new markerLibrary.AdvancedMarkerElement({
            map: hasSaved ? map : null,
            position: start,
            gmpDraggable: true,
            title: 'Drag to the exact entrance'
        });

        var geocoder = new geocodingLibrary.Geocoder();

        function writePoint(lat, lng, placeId) {
            byId('Latitude').value = lat.toFixed(6);
            byId('Longitude').value = lng.toFixed(6);
            byId('PlaceId').value = placeId || '';
            setStatus('Location set (' + lat.toFixed(6) + ', ' + lng.toFixed(6) + '). Drag the pin to adjust the exact entrance.', false);
        }

        // Dragging the pin or clicking the map changes the point and refreshes the address.
        function movePoint(lat, lng) {
            marker.map = map;
            marker.position = { lat: lat, lng: lng };
            writePoint(lat, lng, '');

            geocoder.geocode({ location: { lat: lat, lng: lng } }).then(function (response) {
                var result = response && response.results && response.results[0];
                if (!result) return;
                byId('PlaceId').value = result.place_id || '';
                fillAddress(fromGeocoder(result.address_components));
            }).catch(function () {
                setStatus('Location set. The address could not be filled in, please check it below.', false);
            });
        }

        function positionOf(latLng) {
            return {
                lat: typeof latLng.lat === 'function' ? latLng.lat() : latLng.lat,
                lng: typeof latLng.lng === 'function' ? latLng.lng() : latLng.lng
            };
        }

        marker.addListener('dragend', function () {
            var p = positionOf(marker.position);
            movePoint(p.lat, p.lng);
        });

        map.addListener('click', function (event) {
            var p = positionOf(event.latLng);
            movePoint(p.lat, p.lng);
        });

        var autocomplete = new placesLibrary.PlaceAutocompleteElement({ includedRegionCodes: ['eg'] });
        byId('placeSearch').appendChild(autocomplete);

        autocomplete.addEventListener('gmp-select', async function (event) {
            try {
                var place = event.placePrediction.toPlace();
                await place.fetchFields({ fields: ['id', 'location', 'addressComponents'] });
                if (!place.location) return;

                var p = positionOf(place.location);
                marker.map = map;
                marker.position = p;
                map.setCenter(p);
                map.setZoom(17);

                writePoint(p.lat, p.lng, place.id);
                fillAddress(fromPlace(place.addressComponents));
            } catch (e) {
                setStatus('That place could not be loaded. Try another search or drag the pin.', true);
            }
        });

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
    }

    init().catch(function () {
        setStatus('The map could not be loaded. You can paste a Google Maps link instead.', true);
        openFallback();
    });
})();
