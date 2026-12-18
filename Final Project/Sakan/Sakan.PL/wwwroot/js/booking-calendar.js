(function () {
    var form = document.getElementById('bookingForm');
    var checkInInput = document.getElementById('checkIn');
    var checkOutInput = document.getElementById('checkOut');
    if (!form || !checkInInput || !checkOutInput || typeof flatpickr === 'undefined')
        return;

    var blockedNights = {};
    try {
        JSON.parse(form.getAttribute('data-blocked') || '[]').forEach(function (night) {
            blockedNights[night] = true;
        });
    } catch (e) {
        blockedNights = {};
    }

    var today = new Date();
    today = new Date(today.getFullYear(), today.getMonth(), today.getDate());

    var lastCheckOut = null;   
    var inPicker = null;
    var outPicker = null;

    function addDays(date, days) {
        return new Date(date.getFullYear(), date.getMonth(), date.getDate() + days);
    }

    function isBlockedNight(date) {
        return blockedNights[flatpickr.formatDate(date, 'Y-m-d')] === true;
    }

    function checkInDisabled(date) {
        return isBlockedNight(date);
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

    function onCheckInChange(selectedDates) {
        lastCheckOut = null;
        if (!selectedDates.length) {
            outPicker.set('minDate', addDays(today, 1));
            return;
        }

        var start = selectedDates[0];
        for (var i = 0; i < 400; i++) {
            var day = addDays(start, i);
            if (isBlockedNight(day)) {
                lastCheckOut = day;  
                break;
            }
        }

        var minOut = addDays(start, 1);
        outPicker.set('minDate', minOut);

        var current = outPicker.selectedDates[0];
        if (current && (current < minOut || (lastCheckOut && current > lastCheckOut)))
            outPicker.clear();

        outPicker.redraw();
        setTimeout(function () { outPicker.open(); }, 0);
    }

    outPicker = flatpickr(checkOutInput, {
        dateFormat: 'Y-m-d',
        minDate: addDays(today, 1),
        disable: [checkOutDisabled],
        disableMobile: true,
        onDayCreate: function (selected, str, instance, dayElem) {
            markBooked(dayElem, isBlockedNight(addDays(dayElem.dateObj, -1)));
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

    if (inPicker.selectedDates.length) {
        lastCheckOut = null;
        var start = inPicker.selectedDates[0];
        for (var i = 0; i < 400; i++) {
            var day = addDays(start, i);
            if (isBlockedNight(day)) { lastCheckOut = day; break; }
        }
        outPicker.set('minDate', addDays(start, 1));
        outPicker.redraw();
    }

    form.addEventListener('submit', function (e) {
        if (!checkInInput.value || !checkOutInput.value) {
            e.preventDefault();
            (checkInInput.value ? outPicker : inPicker).open();
        }
    });
})();