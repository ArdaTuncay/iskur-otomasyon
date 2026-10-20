// İzin / Mazeret sayfası: tür değişince Bitiş alanını gösterir/gizler (mazeret tek gündür), etiket ve açıklama metnini değiştirir.
// Belge seçilince düğmede dosya adı görünür. Tarih ve belge kuralları sunucuda kontrol edilir;
// bu kod sadece formun görünümünü ayarlar.
(function () {
    var form = document.getElementById("requestForm");
    var helper = document.getElementById("requestHelper");

    form.querySelectorAll('input[name="Form.Type"]').forEach(function (radio) {
        radio.addEventListener("change", function () {
            var isExcuse = radio.value === "Excuse";
            document.getElementById("endField").hidden = isExcuse;
            document.getElementById("startLabel").textContent = isExcuse ? "Tarih" : "Başlangıç";
            if (radio.value === "Leave") helper.textContent = helper.dataset.leave;
            else if (isExcuse) helper.textContent = helper.dataset.excuse;
            else helper.textContent = helper.dataset.health;
        });
    });

    document.getElementById("attachment").addEventListener("change", function () {
        var text = document.getElementById("attachmentText");
        text.textContent = this.files.length > 0 ? "Belge: " + this.files[0].name : "Belge ekle (isteğe bağlı)";
    });
})();
