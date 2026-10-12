// İzin / Mazeret sayfası: tür değişince Bitiş alanını gösterir/gizler, etiket ve açıklama metnini değiştirir.
// Belge seçilince düğmede dosya adı görünür. Tarih ve belge kuralları sunucuda kontrol edilir;
// bu kod sadece formun görünümünü ayarlar.
(function () {
    var form = document.getElementById("requestForm");
    var helper = document.getElementById("requestHelper");

    form.querySelectorAll('input[name="Form.Type"]').forEach(function (radio) {
        radio.addEventListener("change", function () {
            var isLeave = radio.value === "Leave";
            document.getElementById("endField").hidden = !isLeave;
            document.getElementById("startLabel").textContent = isLeave ? "Başlangıç" : "Tarih";
            helper.textContent = isLeave ? helper.dataset.leave : helper.dataset.excuse;
        });
    });

    document.getElementById("attachment").addEventListener("change", function () {
        var text = document.getElementById("attachmentText");
        text.textContent = this.files.length > 0 ? "Belge: " + this.files[0].name : "Belge ekle (isteğe bağlı)";
    });
})();
