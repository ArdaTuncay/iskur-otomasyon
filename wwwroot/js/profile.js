// Profil > Bildirimler: bir anahtar değişince tercih hemen kaydedilir (ayrı bir "Kaydet" düğmesi yok, tasarımdaki gibi).
(function () {
    var form = document.getElementById("notifyForm");
    form.querySelectorAll(".toggle-input").forEach(function (input) {
        input.addEventListener("change", function () {
            form.submit();
        });
    });
})();
