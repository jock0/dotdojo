// The Question of the day page (Pages/QuestionOfTheDayPage.razor). The widget counts the visitor's answer
// (POST /api/widget/answer) and says so with a "dotdojo-answer" event that carries the totals of the day; this file
// then updates the "Today" card and shows the detail by answer and by site, hidden until then so as to give nothing
// away. A file, not an inline script (CSP); the texts come from data attributes, in the language of the page; nothing
// from the network becomes HTML (textContent only), and no style is set: bars are <progress> elements.
(() => {
    const card = document.querySelector("[data-today]");
    if (!card) return;

    const el = (tag, className, text) => {
        const node = document.createElement(tag);
        if (className) node.className = className;
        if (text !== undefined) node.textContent = text;
        return node;
    };

    const percent = (part, whole) => whole === 0 ? 0 : Math.round(100 * part / whole);
    const shownPercent = value => card.dataset.percent.replace("{0}", value);
    const answers = count => (count === 1 ? card.dataset.answersOne : card.dataset.answersMany).replace("{0}", count);

    const bar = value => {
        const progress = el("progress", "progress thin");
        progress.max = 100;
        progress.value = value;
        return progress;
    };

    document.addEventListener("dotdojo-answer", event => {
        const { tally, options, correctKeys } = event.detail || {};
        if (!tally) return;

        card.querySelector("[data-today-answers]").textContent = answers(tally.answers);
        card.querySelector("[data-today-rate]").textContent = shownPercent(percent(tally.correct, tally.answers));
        card.querySelector("[data-today-bar]").value = percent(tally.correct, tally.answers);

        // By answer, in the order and with the letters the visitor saw; the right answer has its mark, not only a colour.
        const counts = new Map(tally.options.map(o => [o.key, o.count]));
        const right = new Set(correctKeys);
        const byAnswer = card.querySelector("[data-by-answer]");
        byAnswer.replaceChildren(...options.map(option => {
            const share = percent(counts.get(option.key) || 0, tally.answers);
            const isRight = right.has(option.key);
            const item = el("li");
            item.dataset.key = option.key;
            item.append(
                el("span", isRight ? "key right" : "key", option.letter),
                bar(share),
                el("span", "share", `${isRight ? "✔ " : ""}${shownPercent(share)}`));
            return item;
        }));

        const bySite = card.querySelector("[data-by-site]");
        bySite.replaceChildren(...tally.sources.map(source => {
            const item = el("li");
            const name = source.source === "autre" ? card.dataset.otherSource : source.source;
            item.append(el("span", "site", name), el("span", "share", String(source.answers)));
            return item;
        }));

        card.querySelector("[data-detail-note]").hidden = true;
        card.querySelector("[data-detail]").hidden = false;
    });
})();
