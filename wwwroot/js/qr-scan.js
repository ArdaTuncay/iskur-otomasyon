// Öğrencinin QR sayfası: "Kamerayı Aç" telefonun kamerasını açar (capture), çekilen fotoğraftaki kod jsQR ile tarayıcıda
// çözülür. Kodun içi ".../Student/Qr?t=imzalı-kod" adresidir; yalnız t alınıp bu sayfaya gidilir, sunucu kodu her zamanki
// gibi doğrular. Canlı kamera görüntüsü (getUserMedia) HTTPS ister; demo HTTP ile çalıştığı için fotoğraf kullanılır.
(function () {
    var input = document.getElementById("qrPhoto");
    if (!input) return;   // sonuç ya da onay kartı açıkken düğme yok
    var message = document.getElementById("qrScanMessage");

    function showError(text) {
        message.textContent = text;
        message.hidden = false;
    }

    // Fotoğraftaki kodun metni, bulunamazsa null. Fotoğraf önce küçültülüp denenir (hızlı), olmazsa daha büyük hâli.
    function readCode(image) {
        var sizes = [800, 1600];
        for (var i = 0; i < sizes.length; i++) {
            var scale = Math.min(1, sizes[i] / Math.max(image.width, image.height));
            var canvas = document.createElement("canvas");
            canvas.width = Math.round(image.width * scale);
            canvas.height = Math.round(image.height * scale);
            var context = canvas.getContext("2d");
            context.drawImage(image, 0, 0, canvas.width, canvas.height);
            var pixels = context.getImageData(0, 0, canvas.width, canvas.height);
            var code = jsQR(pixels.data, pixels.width, pixels.height);
            if (code) return code.data;
            if (scale === 1) break;   // fotoğraf zaten küçük, büyüğünü denemeye gerek yok
        }
        return null;
    }

    // Kodun içindeki t. Yalnız bu sayfanın adresi kabul edilir; başka bir adres içeren koda gidilmez.
    function tokenFrom(text) {
        try {
            var url = new URL(text);
            if (url.pathname.toLowerCase() !== window.location.pathname.toLowerCase()) return null;
            return url.searchParams.get("t");
        } catch (e) {
            return null;   // kodun içi adres değil
        }
    }

    input.addEventListener("change", function () {
        if (input.files.length === 0) return;
        message.hidden = true;
        var photo = URL.createObjectURL(input.files[0]);
        var image = new Image();
        image.onload = function () {
            URL.revokeObjectURL(photo);
            input.value = "";   // aynı düğmeyle yeniden çekilebilsin
            var text = readCode(image);
            var token = text ? tokenFrom(text) : null;
            if (!text) return showError("Kod okunamadı. Kodu ortalayıp yakından yeniden çekin.");
            if (!token) return showError("Bu kod bir giriş/çıkış kodu değil.");
            window.location.href = window.location.pathname + "?t=" + encodeURIComponent(token);   // özet ve onay kartı
        };
        image.onerror = function () {
            showError("Fotoğraf açılamadı, yeniden deneyin.");
        };
        image.src = photo;
    });
})();
