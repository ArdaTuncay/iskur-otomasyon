// Birimler ve Kontenjan: − / + düğmeleri sayıyı ve toplamı anında günceller, sınırda düğme pasifleşir.
// Kayıt "Değişiklikleri kaydet" ile yapılır; 1–30 sınırı sunucuda da kontrol edilir.
// "Yeni birim ekle" düğmesi gizli formu açar.
(function () {
    document.getElementById("unitAddToggle").addEventListener("click", function () {
        this.hidden = true;
        document.getElementById("unitAddForm").hidden = false;
        document.getElementById("newUnitName").focus();
    });

    var form = document.getElementById("unitsForm");
    var min = parseInt(form.dataset.min, 10);
    var max = parseInt(form.dataset.max, 10);

    function updateTotal() {
        var total = 0;
        form.querySelectorAll('input[type="hidden"][name^="quotas"]').forEach(function (input) {
            total += parseInt(input.value, 10);
        });
        document.getElementById("quotaTotal").textContent = total;
    }

    form.querySelectorAll(".stepper").forEach(function (stepper) {
        var input = stepper.querySelector('input[type="hidden"]');
        var value = stepper.querySelector(".stepper__value");
        var buttons = stepper.querySelectorAll(".stepper__button");

        buttons.forEach(function (button) {
            button.addEventListener("click", function () {
                var next = parseInt(input.value, 10) + parseInt(button.dataset.step, 10);
                if (next < min || next > max) return;

                input.value = next;
                value.textContent = next;
                buttons[0].disabled = next <= min;
                buttons[1].disabled = next >= max;
                updateTotal();

                // Kaydedilmemiş değişiklik var: "kaydedildi" çipi yerine bilgi metni
                var status = document.getElementById("unitsStatus");
                status.className = "units-hint";
                status.removeAttribute("role");
                status.textContent = "Değişiklikler kaydedilene kadar öğrenci ekranlarına yansımaz.";
            });
        });
    });
})();
