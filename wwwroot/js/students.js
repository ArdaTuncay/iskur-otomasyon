// Öğrenciler, toplu birim atama: seçilen öğrenci sayısını yazar, "Tümünü seç" kutusunu işler ve
// hiç öğrenci seçilmemişken "Birim ata" düğmesini pasif tutar. Kontroller sunucuda da var.
(function () {
    var all = document.getElementById("pickAll");
    var boxes = document.querySelectorAll('input[name="studentIds"]');
    var count = document.getElementById("pickCount");
    var submit = document.getElementById("pickSubmit");

    function update() {
        var checked = 0;
        boxes.forEach(function (box) { if (box.checked) checked++; });
        count.textContent = checked + " öğrenci seçildi";
        submit.disabled = checked === 0;
        all.checked = checked > 0 && checked === boxes.length;
        all.indeterminate = checked > 0 && checked < boxes.length;   // bir kısmı seçiliyse kutu yarım görünür
    }

    all.addEventListener("change", function () {
        boxes.forEach(function (box) { box.checked = all.checked; });
        update();
    });
    boxes.forEach(function (box) { box.addEventListener("change", update); });
    update();
})();
