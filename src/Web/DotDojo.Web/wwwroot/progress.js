// The public pages are rendered on the server, which does not know the visitor: the learner id lives in this browser
// (ADR 0007). This file reads the learner's progress (api/learners/{id}/progress) and fills in, on the Katas page, the
// mastery of each theme card and the grade card; on the home page, it shows the button of the next belt's exam once
// its pass mark is reached (ADR 0011). In Dojo mode it also opens, on the Katas page, the levels of the learner's
// belt: the server renders the white belt's. Without an id, the pages stay as served: mastery 0, "Start", no exam
// button, Junior and Medior only. In free mode (data-mode="libre" on the page) nothing is counted: it does nothing.
// A file, not an inline script (CSP); the texts come from data attributes, in the language of the page.
(() => {
    const belts = ["White", "Yellow", "Green", "Blue", "Brown", "Black"];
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
            // The template carries the typography of the language: "56 %" with a no-break space in French, "56%" in English.
            const shown = card.querySelector("[data-mastery]");
            shown.textContent = shown.dataset.template.replace("{0}", percent);
            card.querySelector("[data-mastery-bar]").value = percent;
            if (percent > 0) {
                card.querySelector("[data-action]").textContent = card.dataset.continue;
                card.setAttribute("aria-label", card.dataset.continueLabel);
            }
        }
    }

    // A level opens at the belt named by its data-unlock: the pills become links, the notes and the cards follow.
    function openLevels(belt) {
        const rank = Math.max(0, belts.indexOf(belt));
        const isOpen = element => belts.indexOf(element.dataset.unlock) <= rank;
        const open = [];
        const pills = document.querySelectorAll("[data-level-pill]");

        for (const pill of pills) {
            if (isOpen(pill)) {
                open.push(pill.dataset.level);
                pill.href = pill.dataset.href;
                pill.classList.remove("lock");
                pill.removeAttribute("aria-disabled");
                pill.removeAttribute("title");
            }
        }

        for (const note of document.querySelectorAll("[data-lock-note], [data-locked-message]")) {
            note.hidden = isOpen(note);
        }

        const all = document.querySelector("[data-all-levels]");
        if (all) {
            all.textContent = open.length === pills.length ? all.dataset.all : all.dataset.template.replace("{0}", open.join(" + "));
        }

        const grid = document.querySelector("[data-level-grid]");
        if (!grid) {
            return;
        }

        const chosen = grid.dataset.level;
        for (const item of grid.querySelectorAll("[data-counts]")) {
            const counts = JSON.parse(item.dataset.counts);
            const levels = (chosen ? [chosen] : open).filter(level => open.includes(level) && counts[level] > 0);
            const count = levels.reduce((sum, level) => sum + counts[level], 0);
            item.hidden = count === 0;
            item.querySelector("[data-levels]").textContent = levels.join(" · ");
            if (!chosen) {
                item.querySelector("[data-count]").textContent = count === 1 ? grid.dataset.one : grid.dataset.many.replace("{0}", count);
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

    // The exam of the next belt, from the home page: offered at the pass mark only, outside the 24 hours after a failure.
    function offerExam(button, progress, id) {
        const next = (progress.grades || []).find(g => g.state === "Next");
        if (!next || !next.ready || next.retakeAvailableOnUtc) {
            button.hidden = true;
            return;
        }

        button.textContent = button.dataset.template.replace("{0}", JSON.parse(button.dataset.beltColours)[next.grade]);
        button.hidden = false;
        button.onclick = async () => {
            button.disabled = true;
            try {
                const response = await fetch("api/grade-exams", {
                    method: "POST",
                    headers: { "Content-Type": "application/json" },
                    body: JSON.stringify({ learnerId: id, grade: next.grade })
                });
                if (response.ok) {
                    const { id: examId } = await response.json();
                    window.location.assign(`${button.dataset.examPath}${examId}`);
                    return;
                }
            } catch {
                // Offline: the button comes back.
            }
            button.disabled = false;
        };
    }

    async function refresh() {
        const card = document.querySelector("[data-grade-card]");
        const examButton = document.querySelector("[data-grade-start]");
        const id = learnerId();
        if (document.documentElement.dataset.mode === "libre" || (!card && !examButton) || !id) {
            return;
        }

        try {
            const response = await fetch(`api/learners/${encodeURIComponent(id)}/progress`);
            if (!response.ok) {
                return;
            }

            const progress = await response.json();
            if (card) {
                openLevels(progress.belt);
                fillCards(progress.themes || []);
                fillGrade(card, progress);
            }
            if (examButton) {
                offerExam(examButton, progress, id);
            }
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
