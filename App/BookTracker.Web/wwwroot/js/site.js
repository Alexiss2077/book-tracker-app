// Book Tracker — comportamiento ligero de la interfaz (sin dependencias externas).

// Mostrar / ocultar contraseña: <button data-reveal="#idDelCampo">
document.querySelectorAll("[data-reveal]").forEach(function (btn) {
    btn.addEventListener("click", function () {
        var input = document.querySelector(btn.getAttribute("data-reveal"));
        if (!input) { return; }
        var show = input.type === "password";
        input.type = show ? "text" : "password";
        var icon = btn.querySelector(".bi");
        if (icon) { icon.className = show ? "bi bi-eye-slash" : "bi bi-eye"; }
    });
});

// Código 2FA en 6 casillas. Sin JavaScript se usa el campo de texto normal (mejora progresiva).
(function () {
    var form = document.querySelector("[data-otp-form]");
    if (!form) { return; }
    var boxesWrap = form.querySelector("[data-otp-boxes]");
    var fallback = form.querySelector("[data-otp-fallback]");
    var realInput = fallback.querySelector("input");
    var boxes = Array.prototype.slice.call(boxesWrap.querySelectorAll("input"));
    var timer = form.querySelector("[data-otp-timer]");
    var backupLink = document.querySelector("[data-otp-backup]");
    var usingBackup = false;

    boxesWrap.hidden = false;
    timer.hidden = false;
    fallback.hidden = true;
    if (backupLink) { backupLink.hidden = false; }

    function sync() { realInput.value = boxes.map(function (b) { return b.value; }).join(""); }

    boxes.forEach(function (box, i) {
        box.addEventListener("input", function () {
            box.value = box.value.replace(/\D/g, "").slice(-1);
            sync();
            if (box.value && i < boxes.length - 1) { boxes[i + 1].focus(); }
            if (realInput.value.length === boxes.length) { form.requestSubmit ? form.requestSubmit() : form.submit(); }
        });
        box.addEventListener("keydown", function (e) {
            if (e.key === "Backspace" && !box.value && i > 0) { boxes[i - 1].focus(); }
        });
        box.addEventListener("paste", function (e) {
            var digits = (e.clipboardData || window.clipboardData).getData("text").replace(/\D/g, "").slice(0, boxes.length);
            if (!digits) { return; }
            e.preventDefault();
            boxes.forEach(function (b, k) { b.value = digits[k] || ""; });
            sync();
            boxes[Math.min(digits.length, boxes.length) - 1].focus();
        });
    });
    boxes[0].focus();

    form.addEventListener("submit", function () { if (!usingBackup) { sync(); } });

    if (backupLink) {
        backupLink.addEventListener("click", function (e) {
            e.preventDefault();
            usingBackup = true;
            boxesWrap.hidden = true;
            timer.hidden = true;
            fallback.hidden = false;
            realInput.value = "";
            realInput.placeholder = "Código de respaldo";
            realInput.focus();
            backupLink.hidden = true;
        });
    }

    // Los códigos TOTP cambian cada 30 s (RFC 6238): cuenta regresiva según la hora del equipo
    var ring = timer.querySelector(".bt-otp-ring");
    var secondsEl = timer.querySelector("[data-otp-seconds]");
    function tick() {
        var left = 30 - (Math.floor(Date.now() / 1000) % 30);
        secondsEl.textContent = left;
        ring.style.setProperty("--p", Math.round(left / 30 * 100));
    }
    tick();
    setInterval(tick, 1000);
})();
