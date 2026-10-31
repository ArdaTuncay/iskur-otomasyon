// Çalışma Planı: bir günün vardiyası değişince toplam gün sayısını (yarım gün 0,5) ve seçili hücreyi anında günceller;
// seçilen vardiya dersle çakışıyorsa açıklama alanını zorunlu yapar. Sadece ekranı hızlandırır, asıl kontrol sunucudadır.
(function () {
    var form = document.getElementById('planForm');
    if (!form) return;
    var selects = form.querySelectorAll('select[name^="days["]');
    var total = document.getElementById('planTotal');
    var note = document.getElementById('note');
    var conflictOf = { Full: 'full', Morning: 'morning', Afternoon: 'afternoon' };
    // Değiştirilemeyen seçili günler (ör. personel düzenlemesinde geçmiş günler) toplama sabit olarak eklenir
    var fixedSum = 0;
    form.querySelectorAll('.plan-cell__shift[data-weight]').forEach(function (shift) { fixedSum += parseFloat(shift.dataset.weight); });

    function update() {
        var sum = fixedSum;
        var needsNote = false;
        selects.forEach(function (select) {
            var value = select.value;
            select.closest('.plan-cell').classList.toggle('is-chosen', value !== '');
            if (value === 'Full') sum += 1;
            else if (value !== '') sum += 0.5;
            if (value !== '' && (select.dataset.conflict || '').indexOf(conflictOf[value]) !== -1) needsNote = true;
        });
        total.textContent = sum.toString().replace('.', ',');
        if (note) note.required = needsNote;
    }

    selects.forEach(function (select) { select.addEventListener('change', update); });
    update();
})();
