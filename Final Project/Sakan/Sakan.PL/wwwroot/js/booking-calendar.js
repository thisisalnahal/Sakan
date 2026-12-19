(function () {
    var form = document.getElementById('bookingForm');
    var checkInInput = document.getElementById('checkIn');
    var checkOutInput = document.getElementById('checkOut');
    if (!form || !checkInInput || !checkOutInput || typeof flatpickr === 'undefined')
        return;

    var periodInput = document.getElementById('period');
    var unitsInput = document.getElementById('units');
    var dailyEnd = document.getElementById('dailyEnd');
    var stepper = document.getElementById('stepper');
    var unitsView = document.getElementById('unitsView');
    var unitsMinus = document.getElementById('unitsMinus');
    var unitsPlus = document.getElementById('unitsPlus');
    var limitsHint = document.getElementById('limitsHint');
    var summary = document.getElementById('summary');
    var startLabel = form.querySelector('label[for="checkIn"]');

    // Display only: the server recomputes the end date, the price, the limits and the availability.
    var blockedNights = {};
    var prices = {};
    try {
        JSON.parse(form.getAttribute('data-blocked') || '[]').forEach(function (night) {
            blockedNights[night] = true;
        });
    } catch (e) {
        blockedNights = {};
    }
    try {
        prices = JSON.parse(form.getAttribute('data-prices') || '{}');
    } catch (e) {
        prices = {};
    }
    var currency = form.getAttribute('data-currency') || 'EGP';

    var blockedTimes = Object.keys(blockedNights).map(function (night) {
        var p = night.split('-');
        return new Date(+p[0], +p[1] - 1, +p[2]).getTime();
    }).sort(function (a, b) { return a - b; });

    var UNIT_NAME = { Daily: 'night', Weekly: 'week', Monthly: 'month', Quarterly: 'quarter', Yearly: 'year' };

    var today = new Date();
    today = new Date(today.getFullYear(), today.getMonth(), today.getDate());

    var units = parseInt(unitsInput.value, 10) || 1;
    var lastCheckOut = null;
    var inPicker = null;
    var outPicker = null;

    function currentType() { return periodInput.value; }
    function isDaily() { return currentType() === 'Daily'; }
    function info() { return prices[currentType()] || { amount: 0, min: 1, max: 1 }; }

    function unitLabel(type, count) {
        return UNIT_NAME[type] + (count > 1 ? 's' : '');
    }

    function addDays(date, days) {
        return new Date(date.getFullYear(), date.getMonth(), date.getDate() + days);
    }

    // Same behavior as .NET AddMonths: 31 Jan + 1 month = 28 Feb.
    function addMonths(date, months) {
        var target = new Date(date.getFullYear(), date.getMonth() + months, 1);
        var lastDay = new Date(target.getFullYear(), target.getMonth() + 1, 0).getDate();
        target.setDate(Math.min(date.getDate(), lastDay));
        return target;
    }

    function addUnits(type, date, count) {
        switch (type) {
            case 'Daily': return addDays(date, count);
            case 'Weekly': return addDays(date, 7 * count);
            case 'Monthly': return addMonths(date, count);
            case 'Quarterly': return addMonths(date, 3 * count);
            default: return addMonths(date, 12 * count);
        }
    }

    function formatDate(date) {
        return flatpickr.formatDate(date, 'Y-m-d');
    }

    function isBlockedNight(date) {
        return blockedNights[formatDate(date)] === true;
    }

    function firstBlockedOnOrAfter(start) {
        var t = start.getTime();
        for (var i = 0; i < blockedTimes.length; i++) {
            if (blockedTimes[i] >= t) return new Date(blockedTimes[i]);
        }
        return null;
    }

    // A start date is unusable when a night of the whole stay is already booked.
    function checkInDisabled(date) {
        if (isDaily()) return isBlockedNight(date);

        var blocked = firstBlockedOnOrAfter(date);
        if (!blocked) return false;
        return blocked < addUnits(currentType(), date, units);
    }

    function checkOutDisabled(date) {
        var start = inPicker && inPicker.selectedDates[0];
        if (start) {
            if (date <= start) return true;
            if (lastCheckOut && date > lastCheckOut) return true;
            return false;
        }
        return isBlockedNight(addDays(date, -1));
    }

    function markBooked(dayElem, isBooked) {
        if (isBooked) dayElem.classList.add('sk-booked');
    }

    // Stepper bounds: the host's limits for this rental type, cut by the next booked night.
    function limitsFor(start) {
        var data = info();
        var min = data.min;
        var max = data.max;

        if (start) {
            var blocked = firstBlockedOnOrAfter(start);
            if (blocked) {
                var available = 0;
                while (available < max && addUnits(currentType(), start, available + 1) <= blocked) available++;
                max = Math.min(max, available);
            }
        }

        return { min: min, max: Math.max(min, max) };
    }

    function showSummary(start, end, count) {
        var data = info();
        var total = (data.amount * count).toLocaleString('en-US');
        summary.textContent = formatDate(start) + ' to ' + formatDate(end)
            + ' (' + count + ' ' + unitLabel(currentType(), count) + ') | '
            + count + ' x ' + data.amount + ' = ' + total + ' ' + currency;
    }

    function render() {
        var type = currentType();
        var data = info();
        var start = inPicker.selectedDates[0] || null;
        summary.textContent = '';

        if (isDaily()) {
            limitsHint.textContent = 'Allowed: ' + data.min + ' to ' + data.max + ' nights.';
            var end = outPicker.selectedDates[0] || null;
            if (!start || !end || end <= start) return;

            units = Math.round((end - start) / 864e5);
            unitsInput.value = units;

            if (units < data.min || units > data.max) {
                summary.textContent = 'Daily stays on this listing must be ' + data.min + ' to ' + data.max + ' nights.';
                return;
            }

            showSummary(start, end, units);
            return;
        }

        var lim = limitsFor(start);
        units = Math.min(Math.max(units, lim.min), lim.max);
        unitsInput.value = units;
        unitsView.value = units + ' ' + unitLabel(type, units);
        unitsMinus.disabled = units <= lim.min;
        unitsPlus.disabled = units >= lim.max;

        limitsHint.textContent = lim.min === lim.max
            ? 'Allowed: exactly ' + lim.min + ' ' + unitLabel(type, lim.min) + '.'
            : 'Allowed: ' + lim.min + ' to ' + lim.max + ' ' + unitLabel(type, lim.max) + '.';

        if (start) showSummary(start, addUnits(type, start, units), units);
    }

    function updateDailyEndLimit(start) {
        lastCheckOut = null;
        if (!start) {
            outPicker.set('minDate', addDays(today, 1));
            return;
        }

        lastCheckOut = firstBlockedOnOrAfter(start);

        var minOut = addDays(start, 1);
        outPicker.set('minDate', minOut);

        var current = outPicker.selectedDates[0];
        if (current && (current < minOut || (lastCheckOut && current > lastCheckOut)))
            outPicker.clear();

        outPicker.redraw();
    }

    function onCheckInChange(selectedDates) {
        if (!isDaily()) {
            render();
            return;
        }

        updateDailyEndLimit(selectedDates[0] || null);
        if (selectedDates.length)
            setTimeout(function () { outPicker.open(); }, 0);
        render();
    }

    // Re-checks the picked start date after the rental type or the duration changed.
    function refresh() {
        var start = inPicker.selectedDates[0];
        var cleared = false;
        if (start && !isDaily() && checkInDisabled(start)) {
            inPicker.clear();
            cleared = true;
        }

        inPicker.redraw();
        render();

        if (cleared)
            summary.textContent = 'That start date is not free for the chosen rental type. Pick another date.';
    }

    function applyType() {
        var daily = isDaily();
        dailyEnd.hidden = !daily;
        stepper.hidden = daily;
        checkOutInput.required = daily;
        if (startLabel) startLabel.textContent = daily ? 'Check-in' : 'Start date';

        if (daily) updateDailyEndLimit(inPicker.selectedDates[0] || null);
        refresh();
    }

    outPicker = flatpickr(checkOutInput, {
        dateFormat: 'Y-m-d',
        minDate: addDays(today, 1),
        disable: [checkOutDisabled],
        disableMobile: true,
        onDayCreate: function (selected, str, instance, dayElem) {
            markBooked(dayElem, isBlockedNight(addDays(dayElem.dateObj, -1)));
        },
        onChange: function () {
            render();
        }
    });

    inPicker = flatpickr(checkInInput, {
        dateFormat: 'Y-m-d',
        minDate: today,
        disable: [checkInDisabled],
        disableMobile: true,
        onDayCreate: function (selected, str, instance, dayElem) {
            markBooked(dayElem, isBlockedNight(dayElem.dateObj));
        },
        onChange: function (selectedDates) {
            onCheckInChange(selectedDates);
        }
    });

    Array.prototype.forEach.call(form.querySelectorAll('input[name="periodChoice"]'), function (radio) {
        radio.addEventListener('change', function () {
            periodInput.value = radio.value;
            units = info().min;
            applyType();
        });
    });

    unitsMinus.addEventListener('click', function () {
        units--;
        refresh();
    });

    unitsPlus.addEventListener('click', function () {
        units++;
        refresh();
    });

    form.addEventListener('submit', function (e) {
        if (!checkInInput.value) {
            e.preventDefault();
            inPicker.open();
            return;
        }

        if (isDaily() && !checkOutInput.value) {
            e.preventDefault();
            outPicker.open();
        }
    });

    applyType();
})();
