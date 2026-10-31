// Çalışma Planı takvimi (öğrenci ve Fakülte Yönetimi'nin plan düzenlemesi): boş güne dokununca tam gün seçilir, seçili güne
// dokununca altta vardiya çubuğu açılır (Tam gün / Öğleden önce / Öğleden sonra / Kaldır). Seçim gizli alana yazılır; toplam gün,
// hafta toplamları ve dersli vardiyada açıklamanın zorunluluğu anında güncellenir. Sadece ekranı kolaylaştırır, kontrol sunucudadır.
(function () {
    var form = document.getElementById('planForm');
    var bar = document.getElementById('shiftBar');
    if (!form || !bar) return;   // salt okunur takvim
    var cells = form.querySelectorAll('button.plan-cell[data-date]');
    var options = bar.querySelectorAll('[data-shift]');
    var total = document.getElementById('planTotal');
    var note = document.getElementById('note');
    var max = parseFloat(form.querySelector('.plan-grid').dataset.max);
    var labels = { Full: 'Tam', Morning: 'ÖÖ', Afternoon: 'ÖS' };   // hücredeki kısa yazı; tam adı vardiya çubuğunda
    var conflictOf = { Full: 'full', Morning: 'morning', Afternoon: 'afternoon' };
    var active = null;

    function weight(shift) { return shift === 'Full' ? 1 : (shift ? 0.5 : 0); }
    function text(n) { return n.toString().replace('.', ','); }
    function conflicts(cell, shift) { return shift !== '' && (cell.dataset.conflict || '').indexOf(conflictOf[shift]) !== -1; }

    function setShift(cell, shift) {
        form.querySelector('input[name="days[' + cell.dataset.date + ']"]').value = shift;
        cell.dataset.shift = shift;
        cell.setAttribute('aria-pressed', shift !== '' ? 'true' : 'false');
        cell.classList.toggle('is-chosen', shift !== '');
        cell.classList.toggle('is-full', shift === 'Full');
        cell.classList.toggle('is-morning', shift === 'Morning');
        cell.classList.toggle('is-afternoon', shift === 'Afternoon');
        cell.querySelector('.plan-cell__shift').textContent = labels[shift] || '';
        update();
    }

    // Vardiya çubuğunu seçili gün için açar: başlık, işaretli vardiya ve dersle çakışan vardiyalar
    function open(cell) {
        if (active) active.classList.remove('is-active');
        active = cell;
        cell.classList.add('is-active');
        document.getElementById('shiftBarTitle').textContent = cell.dataset.name;
        options.forEach(function (option) {
            var shift = option.dataset.shift;
            if (shift !== '') option.setAttribute('aria-pressed', shift === cell.dataset.shift ? 'true' : 'false');
            option.classList.toggle('is-conflict', conflicts(cell, shift));
        });
        document.getElementById('shiftBarNote').hidden = !conflicts(cell, cell.dataset.shift);
        bar.hidden = false;
    }

    function close() {
        if (active) active.classList.remove('is-active');
        active = null;
        bar.hidden = true;
    }

    // Toplam gün, hafta toplamları (değiştirilemeyen seçili günler dahil) ve açıklama zorunluluğu
    function update() {
        var sum = 0, weeks = {}, needsNote = false;
        form.querySelectorAll('.plan-cell[data-weight]').forEach(function (cell) {
            var w = parseFloat(cell.dataset.weight) || 0;
            sum += w;
            weeks[cell.dataset.week] = (weeks[cell.dataset.week] || 0) + w;
        });
        cells.forEach(function (cell) {
            var w = weight(cell.dataset.shift);
            sum += w;
            weeks[cell.dataset.week] = (weeks[cell.dataset.week] || 0) + w;
            if (conflicts(cell, cell.dataset.shift)) needsNote = true;
        });
        form.querySelectorAll('[data-week-total]').forEach(function (span) {
            var w = weeks[span.dataset.weekTotal] || 0;
            span.textContent = text(w) + '/' + max;
            span.classList.toggle('is-over', w > max);
        });
        total.textContent = text(sum);
        if (note) note.required = needsNote;
    }

    cells.forEach(function (cell) {
        cell.addEventListener('click', function () {
            if (cell.dataset.shift === '') setShift(cell, 'Full');
            open(cell);
        });
    });
    options.forEach(function (option) {
        option.addEventListener('click', function () {
            if (!active) return;
            setShift(active, option.dataset.shift);
            if (option.dataset.shift === '') close(); else open(active);
        });
    });
    update();
})();
