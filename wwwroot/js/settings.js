// Ayarlar: en az / en fazla gün − / + düğmeleri sayıyı anında günceller (1 ≤ en az ≤ en fazla ≤ 5),
// sınırdaki düğme soluklaşır. "Tatil / muafiyet günü ekle" satır içi formu açar. Aktif dönem değişince
// Başlangıç/Bitiş ve sınav tarihleri o dönemin tarihlerini gösterir. Kurallar sunucuda da kontrol edilir.
(function () {
    var LIMIT_MIN = 1;
    var LIMIT_MAX = 5;
    var minStepper = document.querySelector('.stepper[data-role="min"]');
    var maxStepper = document.querySelector('.stepper[data-role="max"]');

    function read(stepper) {
        return parseInt(stepper.querySelector('input[type="hidden"]').value, 10);
    }

    function write(stepper, value) {
        stepper.querySelector('input[type="hidden"]').value = value;
        stepper.querySelector(".stepper__value").textContent = value;
    }

    // En az gün en fazla günü geçemez; bu yüzden iki sayaç birbirinin sınırını belirler
    function refresh() {
        var min = read(minStepper);
        var max = read(maxStepper);
        var minButtons = minStepper.querySelectorAll(".stepper__button");
        var maxButtons = maxStepper.querySelectorAll(".stepper__button");
        minButtons[0].disabled = min <= LIMIT_MIN;
        minButtons[1].disabled = min >= max;
        maxButtons[0].disabled = max <= min;
        maxButtons[1].disabled = max >= LIMIT_MAX;

        // Kaydedilmemiş değişiklik var: "Ayarlar kaydedildi" çipi kalkar
        var saved = document.getElementById("settingsSaved");
        if (saved) saved.remove();
    }

    [minStepper, maxStepper].forEach(function (stepper) {
        stepper.querySelectorAll(".stepper__button").forEach(function (button) {
            button.addEventListener("click", function () {
                write(stepper, read(stepper) + parseInt(button.dataset.step, 10));
                refresh();
            });
        });
    });

    // Bildirim anahtarı değişince de kaydedilmemiş değişiklik var: "Ayarlar kaydedildi" çipi kalkar
    document.querySelectorAll(".toggle-input").forEach(function (input) {
        input.addEventListener("change", function () {
            var saved = document.getElementById("settingsSaved");
            if (saved) saved.remove();
        });
    });

    document.getElementById("term").addEventListener("change", function () {
        var option = this.options[this.selectedIndex];
        document.getElementById("termStart").value = option.dataset.start;
        document.getElementById("termEnd").value = option.dataset.end;
        document.getElementById("midtermStart").value = option.dataset.midtermStart;
        document.getElementById("midtermEnd").value = option.dataset.midtermEnd;
        document.getElementById("finalStart").value = option.dataset.finalStart;
        document.getElementById("finalEnd").value = option.dataset.finalEnd;
    });

    document.getElementById("holidayToggle").addEventListener("click", function () {
        this.hidden = true;
        document.getElementById("holidayForm").hidden = false;
        document.getElementById("holidayName").focus();
    });
})();
