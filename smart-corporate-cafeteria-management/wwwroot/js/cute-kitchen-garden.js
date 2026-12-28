(() => {
    "use strict";

    const loginForm = document.getElementById("loginForm");
    const loader = document.getElementById("login-garden-loader");
    const loaderMessage = document.getElementById("login-garden-loader-message");
    const loaderCancel = document.getElementById("login-garden-cancel");
    let loginMessageTimer = 0;
    let loginLoaderTimer = 0;
    const stopLoginLoaderTimers = () => {
        if (loginMessageTimer) window.clearInterval(loginMessageTimer);
        if (loginLoaderTimer) window.clearTimeout(loginLoaderTimer);
        loginMessageTimer = 0;
        loginLoaderTimer = 0;
    };
    if (loginForm && loader) {
        loginForm.addEventListener("submit", () => {
            if (!loginForm.checkValidity()) return;
            stopLoginLoaderTimers();
            loader.hidden = false;
            const messages = [
                "Checking your sign-in…",
                "Preparing your kitchen garden…",
                "Gathering fresh ingredients…",
                "Almost ready! Let’s make today delicious!"
            ];
            let index = 0;
            loginMessageTimer = window.setInterval(() => {
                index = (index + 1) % messages.length;
                loaderMessage.textContent = messages[index];
            }, 850);
            loginLoaderTimer = window.setTimeout(() => {
                if (loginMessageTimer) window.clearInterval(loginMessageTimer);
                loginMessageTimer = 0;
                loginLoaderTimer = 0;
                loader.hidden = true;
            }, 3500);
        });
        loaderCancel?.addEventListener("click", () => {
            stopLoginLoaderTimers();
            loader.hidden = true;
            window.stop();
        });
        window.addEventListener("pagehide", () => {
            stopLoginLoaderTimers();
        }, { once: true });
    }

    const welcome = document.getElementById("cute-login-welcome");
    if (!welcome) return;

    const nonce = welcome.dataset.welcomeNonce || "";
    try {
        if (nonce && sessionStorage.getItem("cute-login-welcome:" + nonce)) {
            welcome.remove();
            return;
        }
        if (nonce) sessionStorage.setItem("cute-login-welcome:" + nonce, "shown");
    } catch { /* storage may be unavailable; TempData still makes this one response only */ }

    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const skip = welcome.querySelector("[data-dismiss-welcome]");
    const dismiss = () => {
        if (!welcome.isConnected) return;
        welcome.classList.add("is-leaving");
        window.setTimeout(() => welcome.remove(), reducedMotion ? 20 : 340);
    };
    skip?.addEventListener("click", dismiss);
    welcome.addEventListener("keydown", (event) => {
        if (event.key === "Escape") dismiss();
        if (event.key === "Tab" && skip) {
            event.preventDefault();
            skip.focus();
        }
    });
    skip?.focus({ preventScroll: true });
    window.setTimeout(dismiss, reducedMotion ? 180 : 2450);
})();
