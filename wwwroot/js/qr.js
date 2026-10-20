// Personel QR Ekranı: geri sayım, kodun süre dolmadan yenilenmesi, birim seçimi ve tam ekran.
// Yenileme: aynı sayfa yeniden istenir, gelen sayfadaki yeni kod ve son okutmalar bölümü mevcut sayfaya konur.
// (Sayfanın tamamı yeniden yüklenmediği için tam ekran açıkken kapanmaz.) Çalışma saati dışında kod yoktur;
// sayfa dakikada bir yeniden bakar, saat gelince kod kendiliğinden görünür.
(function () {
    var refreshing = false;

    function live() { return document.getElementById("qr-live"); }

    function showCountdown(left) {
        if (!document.getElementById("secondsLeft")) return;   // çalışma saati dışında sayaç yok
        var total = parseInt(live().dataset.windowSeconds, 10);
        document.getElementById("secondsLeft").textContent = left;
        live().querySelector(".qr-timer__fill").style.width = Math.max(0, (left * 100) / total) + "%";
    }

    // Yeni kodu sunucudan alır ve ekrandaki bölümleri değiştirir
    function refresh() {
        refreshing = true;
        fetch(window.location.href, { credentials: "same-origin" })
            .then(function (response) { return response.text(); })
            .then(function (html) {
                var page = new DOMParser().parseFromString(html, "text/html");
                live().replaceWith(page.getElementById("qr-live"));
                document.getElementById("qr-state").replaceWith(page.getElementById("qr-state"));
                document.getElementById("qr-recent").replaceWith(page.getElementById("qr-recent"));
                secondsLeft = parseInt(live().dataset.secondsLeft, 10);
            })
            .catch(function () { secondsLeft = 5; })   // bağlantı koptuysa 5 saniye sonra tekrar dene
            .finally(function () { refreshing = false; });
    }

    var secondsLeft = parseInt(live().dataset.secondsLeft, 10);
    setInterval(function () {
        if (refreshing) return;
        secondsLeft -= 1;
        if (secondsLeft <= 0) {
            refresh();
        } else {
            showCountdown(secondsLeft);
        }
    }, 1000);

    // Birim seçilince sayfa o birimle yeniden yüklenir
    var select = document.getElementById("unitSelect");
    select.addEventListener("change", function () { select.form.submit(); });

    // Tam ekran: kod kartı ekranı kaplar (birimdeki bir ekranda gösterilmek için)
    document.getElementById("fullscreenButton").addEventListener("click", function () {
        var card = document.getElementById("qr-card");
        if (card.requestFullscreen) card.requestFullscreen();
    });
})();
