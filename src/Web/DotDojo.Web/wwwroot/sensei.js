// The sensei of the header and of the home page wears the visitor's belt (ADR 0011), earned in grade exams and kept by
// the server. Every page shows the last belt seen at once, then reads it again from api/learners/{id}/belt. A visitor
// without a learner id (ADR 0007) wears white; none is created here. A file, not an inline script (CSP).
(() => {
    const files = {
        White: "dotdojo-ceinture-blanche.svg",
        Yellow: "dotdojo-ceinture-jaune.svg",
        Green: "dotdojo-ceinture-verte.svg",
        Blue: "dotdojo-ceinture-bleue.svg",
        Brown: "dotdojo-ceinture-marron.svg",
        Black: "dotdojo-ceinture-noire.svg"
    };

    function read(key) {
        try {
            return localStorage.getItem(key);
        } catch {
            return null;
        }
    }

    function apply(belt) {
        const file = files[belt] || files.White;
        for (const image of document.querySelectorAll("img[data-sensei]")) {
            image.src = `_content/DotDojo.Web/${file}`;
        }
    }

    async function refresh() {
        apply(read("dotdojo.belt"));
        const learnerId = read("dotdojo.learnerId");
        if (!learnerId) {
            return;
        }

        try {
            const response = await fetch(`api/learners/${encodeURIComponent(learnerId)}/belt`);
            if (response.ok) {
                const { belt } = await response.json();
                localStorage.setItem("dotdojo.belt", belt);
                apply(belt);
            }
        } catch {
            // Offline or blocked: the last belt seen stays on.
        }
    }

    window.dotdojoSensei = { refresh };

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", refresh);
    } else {
        refresh();
    }

    // Blazor's enhanced navigation swaps the page without reloading the scripts.
    window.addEventListener("load", () => window.Blazor?.addEventListener?.("enhancedload", refresh));
})();
