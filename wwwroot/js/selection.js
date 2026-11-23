// Çalışma Planı: bir gün işaretlenince toplam gün sayısını ve seçili hücreyi anında günceller; işaretlenen gün dersle
// çakışıyorsa açıklama alanını zorunlu yapar. Sadece ekranı hızlandırır, asıl kontrol sunucudadır.
(function () {
    var form = document.getElementById('planForm');
    if (!form) return;
    var boxes = form.querySelectorAll('input[name="days"]');
    var total = document.getElementById('planTotal');
    var note = document.getElementById('note');
    // Değiştirilemeyen seçili günler (ör. personel düzenlemesinde geçmiş günler) toplama sabit olarak eklenir
    var fixedCount = form.querySelectorAll('.plan-cell__shift').length;

    function update() {
        var count = fixedCount;
        var needsNote = false;
        boxes.forEach(function (box) {
            box.closest('.plan-cell').classList.toggle('is-chosen', box.checked);
            if (box.checked) count += 1;
            if (box.checked && box.dataset.conflict === 'true') needsNote = true;
        });
        total.textContent = count;
        if (note) note.required = needsNote;
    }

    boxes.forEach(function (box) { box.addEventListener('change', update); });
    update();
})();
