// The sensei of the header and of the home page wears the visitor's belt (ADR 0011). The belt is kept in the browser
// with the anonymous learner id (ADR 0007), written by the Progress page; a file, not an inline script (CSP).
(() => {
    const files = {
        White: "dotdojo-ceinture-blanche.svg",
        Yellow: "dotdojo-ceinture-jaune.svg",
        Green: "dotdojo-ceinture-verte.svg",
        Blue: "dotdojo-ceinture-bleue.svg",
        Brown: "dotdojo-ceinture-marron.svg",
        Black: "dotdojo-ceinture-noire.svg"
    };

    function belt() {
        try {
            return localStorage.getItem("dotdojo.belt") || "White";
        } catch {
            return "White";
        }
    }

    function apply() {
        const file = files[belt()] || files.White;
        for (const image of document.querySelectorAll("img[data-sensei]")) {
            image.src = `_content/DotDojo.Web/${file}`;
        }
    }

    window.dotdojoSensei = { apply };

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", apply);
    } else {
        apply();
    }

    // Blazor's enhanced navigation swaps the page without reloading the scripts.
    document.addEventListener("enhancedload", apply);
    window.addEventListener("load", () => window.Blazor?.addEventListener?.("enhancedload", apply));
})();
