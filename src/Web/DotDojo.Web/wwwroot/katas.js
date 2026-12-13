// The Katas page is rendered on the server, which does not know the visitor: the learner id lives in this browser
// (ADR 0007). This file reads the learner's progress (api/learners/{id}/progress) and fills in the mastery of each
// theme card and the grade card. Without an id, the page stays as served: mastery 0, "Start", not enough answers.
// A file, not an inline script (CSP); the texts come from data attributes, in the language of the page.
(() => {
    const beltClasses = ["belt-white", "belt-yellow", "belt-green", "belt-blue", "belt-brown", "belt-black"];
    const beltClass = {
        White: "belt-white", Yellow: "belt-yellow", Green: "belt-green",
        Blue: "belt-blue", Brown: "belt-brown", Black: "belt-black"
    };

    function learnerId() {
        try {
            return localStorage.getItem("dotdojo.learnerId");
        } catch {
            return null;
        }
    }

    function fillCards(themes) {
        const mastery = new Map(themes.map(t => [t.themeCode, t.masteredPercent]));
        for (const card of document.querySelectorAll("a[data-theme-code]")) {
            const percent = mastery.get(card.dataset.themeCode) || 0;
            card.querySelector("[data-mastery]").textContent = `${percent} %`;
            card.querySelector("[data-mastery-bar]").value = percent;
            if (percent > 0) {
                card.querySelector("[data-action]").textContent = card.dataset.continue;
                card.setAttribute("aria-label", card.dataset.continueLabel);
            }
        }
    }

    function fillGrade(card, progress) {
        const grades = progress.grades || [];
        const next = grades.find(g => g.state === "Next") || grades.find(g => g.state === "Soon");
        const readiness = card.querySelector("[data-grade-readiness]");
        const threshold = card.querySelector("[data-grade-threshold]");
        const bar = card.querySelector("[data-grade-bar]");

        if (!next) {
            // Every grade passed: the black belt.
            card.querySelector("[data-grade-label]").textContent = card.dataset.allPassed;
            card.querySelector("[data-belt-icon]").remove();
            card.querySelector("[data-grade-name]").textContent = "";
            readiness.textContent = "";
            bar.value = 100;
            return;
        }

        for (const coloured of [card, card.querySelector("[data-belt-icon]")]) {
            coloured.classList.remove(...beltClasses);
            coloured.classList.add(beltClass[next.grade]);
        }
        card.querySelector("[data-grade-name]").textContent = JSON.parse(card.dataset.beltNames)[next.grade];

        if (next.state === "Soon") {
            readiness.textContent = card.dataset.soon;
            threshold.textContent = "";
            bar.value = 0;
        } else if ((next.familiesNeedingAnswers || []).length > 0) {
            // Readiness only means something from 5 answers in every family (ADR 0011).
            readiness.textContent = card.dataset.notEnough;
            threshold.textContent = card.dataset.threshold.replace("{0}", next.passPercent);
            bar.value = 0;
        } else {
            readiness.textContent = card.dataset.readiness.replace("{0}", next.readinessPercent);
            threshold.textContent = card.dataset.threshold.replace("{0}", next.passPercent);
            bar.value = Math.min(100, Math.round(next.readinessPercent * 100 / next.passPercent));
        }
    }

    async function refresh() {
        const card = document.querySelector("[data-grade-card]");
        const id = learnerId();
        if (!card || !id) {
            return;
        }

        try {
            const response = await fetch(`api/learners/${encodeURIComponent(id)}/progress`);
            if (!response.ok) {
                return;
            }

            const progress = await response.json();
            fillCards(progress.themes || []);
            fillGrade(card, progress);
        } catch {
            // Offline or blocked: the page stays as served.
        }
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", refresh);
    } else {
        refresh();
    }

    // Blazor's enhanced navigation swaps the page without reloading the scripts.
    window.addEventListener("load", () => window.Blazor?.addEventListener?.("enhancedload", refresh));
})();
