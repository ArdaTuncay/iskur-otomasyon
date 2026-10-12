// Ders Programı: "Ders programını yükle" ile dosya seçilince form hemen gönderilir (ayrı bir "Gönder" düğmesi yok).
// Dosya kuralları sunucuda kontrol edilir.
(function () {
    document.getElementById("scheduleFile").addEventListener("change", function () {
        if (this.files.length > 0) document.getElementById("scheduleForm").submit();
    });
})();
