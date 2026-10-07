// Gün Seçimi sayfası: bir gün işaretlenince sayaç, çubuk, çipler ve düğme anında güncellenir.
// Asıl doğrulama sunucudadır; bu kod sadece ekranın hızlı tepki vermesi içindir.
(function () {
    var form = document.getElementById("selectionForm");
    var submitButton = document.getElementById("submitButton");
    var countText = document.getElementById("selectedCount");
    var segments = document.querySelectorAll(".progress-bar span");
    var min = parseInt(form.dataset.min, 10);
    var max = parseInt(form.dataset.max, 10);

    // Seçilebilir (state="open") bir kartın görünümünü ayarlar: "selected", "full" ya da "available"
    function setCardLook(card, look) {
        var chip = card.querySelector(".chip");
        var note = card.querySelector(".day-card__note");

        card.classList.toggle("day-card--selected", look === "selected");
        chip.className = "chip";
        note.className = "day-card__note";

        if (look === "selected") {
            chip.classList.add("chip--primary");
            chip.textContent = "Seçildi";
            note.textContent = card.dataset.work;
        } else if (look === "full") {
            chip.classList.add("chip--muted");
            chip.textContent = "Limit doldu";
            note.classList.add("day-card__note--muted");
            note.textContent = "En fazla " + max + " gün seçilebilir";
        } else {
            chip.textContent = "Seçilebilir";
            note.textContent = card.dataset.work;
        }
    }

    function update() {
        // Onaylı günler (işaretli ama kilitli) de sayılır
        var count = form.querySelectorAll('input[type="checkbox"]:checked').length;

        countText.textContent = count;
        segments.forEach(function (segment, index) {
            segment.classList.toggle("is-on", index < count);
        });
        submitButton.disabled = count < min;

        form.querySelectorAll('.day-card[data-state="open"]').forEach(function (card) {
            var box = card.querySelector("input");
            if (box.checked) {
                box.disabled = false;
                setCardLook(card, "selected");
            } else if (count >= max) {
                box.disabled = true;
                setCardLook(card, "full");
            } else {
                box.disabled = false;
                setCardLook(card, "available");
            }
        });
    }

    form.addEventListener("change", function () {
        // Seçim değişti: "gönderildi" ya da hata mesajı artık geçerli değil
        var message = document.getElementById("statusMessage");
        if (message) message.hidden = true;
        update();
    });
})();
