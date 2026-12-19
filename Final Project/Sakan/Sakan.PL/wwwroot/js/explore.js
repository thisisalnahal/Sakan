// Explore (search results) — the few behaviours the page cannot do with CSS alone:
// the city list following the governorate, the check-out date following the check-in date,
// the sort select submitting on change, the loading skeleton while a search runs, and the
// filter rail opening on phones.
// Everything else (chips, paging, the empty state) is a link or a form and works without it,
// and the page has a <noscript> rule so the filters are visible on phones without this file.

(function () {
    'use strict';

    var root = document.getElementById('skExplore');
    if (!root) { return; }

    // ----- Governorate -> City -----
    // The map is one JSON object rendered with the page, so changing governorate does not
    // need a request. Without this script the server renders the same list for the chosen
    // governorate, so the filter still works.
    var governorate = document.getElementById('Governorate');
    var city = document.getElementById('City');
    var cityMap = document.getElementById('sk-city-map');

    if (governorate && city && cityMap) {
        var map = {};
        try { map = JSON.parse(cityMap.textContent) || {}; } catch (e) { map = {}; }

        // Governorate names are free text on the host's side, so look the key up ignoring case.
        var citiesFor = function (name) {
            var wanted = (name || '').toLowerCase();
            var keys = Object.keys(map);
            for (var i = 0; i < keys.length; i++) {
                if (keys[i].toLowerCase() === wanted) { return map[keys[i]] || []; }
            }
            return [];
        };

        var fillCities = function () {
            var chosen = city.value;
            var list = citiesFor(governorate.value);

            city.innerHTML = '';
            var all = document.createElement('option');
            all.value = '';
            all.textContent = 'All cities';
            city.appendChild(all);

            list.forEach(function (name) {
                var option = document.createElement('option');
                option.value = name;
                option.textContent = name;
                if (name.toLowerCase() === chosen.toLowerCase()) { option.selected = true; }
                city.appendChild(option);
            });

            var none = governorate.value === '';
            city.disabled = none;
            if (none) { city.value = ''; }
        };

        governorate.addEventListener('change', fillCities);
        fillCities();
    }

    // ----- Check-out follows check-in -----
    // The server ignores a check-out that is not after the check-in and says so, but it is
    // kinder not to let the guest pick one: the earliest check-out is the day after check-in.
    var checkIn = document.getElementById('CheckIn');
    var checkout = document.getElementById('Checkout');

    function toIso(date) {
        var month = String(date.getMonth() + 1).padStart(2, '0');
        var day = String(date.getDate()).padStart(2, '0');
        return date.getFullYear() + '-' + month + '-' + day;
    }

    if (checkIn && checkout) {
        checkIn.addEventListener('change', function () {
            if (!checkIn.value) { return; }

            var next = new Date(checkIn.value + 'T00:00:00');
            if (isNaN(next.getTime())) { return; }
            next.setDate(next.getDate() + 1);

            var earliest = toIso(next);
            checkout.min = earliest;
            if (checkout.value && checkout.value < earliest) { checkout.value = ''; }
        });
    }

    // ----- Sort submits on change -----
    Array.prototype.forEach.call(document.querySelectorAll('[data-autosubmit]'), function (control) {
        control.addEventListener('change', function () {
            if (control.form) { control.form.submit(); }
        });
    });

    // ----- Loading skeleton -----
    Array.prototype.forEach.call(document.querySelectorAll('form[data-loading-target]'), function (form) {
        form.addEventListener('submit', function () {
            var target = document.getElementById(form.getAttribute('data-loading-target'));
            if (target) { target.classList.add('is-loading'); }
        });
    });

    // Coming back with the browser's Back button can restore this page from the back/forward
    // cache exactly as it was left, skeleton included, and nothing would ever take it off.
    window.addEventListener('pageshow', function () {
        Array.prototype.forEach.call(document.querySelectorAll('.is-loading'), function (element) {
            element.classList.remove('is-loading');
        });
    });

    // ----- Filter rail below 992px -----
    var toggle = root.querySelector('[data-rail-toggle]');
    var close = root.querySelector('[data-rail-close]');
    var rail = root.querySelector('.sk-filter-rail');
    var sheet = window.matchMedia('(max-width: 991.98px)');

    function isOpen() {
        return root.classList.contains('is-rail-open');
    }

    function openRail() {
        if (!rail) { return; }
        root.classList.add('is-rail-open');
        if (toggle) { toggle.setAttribute('aria-expanded', 'true'); }
        var first = rail.querySelector('select, input:not([type="hidden"]), button');
        if (first) { first.focus(); }
    }

    function closeRail(returnFocus) {
        if (!isOpen()) { return; }
        root.classList.remove('is-rail-open');
        if (toggle) { toggle.setAttribute('aria-expanded', 'false'); }
        if (returnFocus && toggle) { toggle.focus(); }
    }

    if (toggle) {
        toggle.addEventListener('click', function () {
            if (isOpen()) { closeRail(true); } else { openRail(); }
        });
    }

    if (close) {
        close.addEventListener('click', function () { closeRail(true); });
    }

    document.addEventListener('keydown', function (event) {
        if (event.key === 'Escape' && isOpen()) {
            closeRail(true);
        }
    });

    // A phone turned sideways, or a resize past the breakpoint, must not leave the panel open
    // in a layout that has a permanent rail again.
    if (sheet.addEventListener) {
        sheet.addEventListener('change', function (event) {
            if (!event.matches) { closeRail(false); }
        });
    }
})();
