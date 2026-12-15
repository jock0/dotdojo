// The Question of the day page (Pages/QuestionOfTheDayPage.razor). The widget counts the visitor's answer
// (POST /api/widget/answer) and says so with a "dotdojo-answer" event that carries the detail of the day by answer;
// this file shows that detail, hidden until then so as to give nothing away, then brings the totals up to date.
//
// The totals have one source: the page as the server renders it, from the same cached query as GET /api/widget/stats,
// which the answer has just made stale. Every [data-live] element (today's count and its sites, the tiles, the chart,
// the table) is taken again from the page served anew, never computed here: the card, the tiles and the table cannot
// disagree. A file, not an inline script (CSP); the answer's detail is set through textContent only, and the page
// served anew is parsed into an inert document whose scripts never run; no style is set: bars are <progress> elements.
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

  const bar = value => {
    const progress = el("progress", "progress thin");
    progress.max = 100;
    progress.value = value;
    return progress;
  };

  // By answer, in the order and with the letters the visitor saw; the right answer has its mark, not only a colour.
  const showByAnswer = (tally, options, correctKeys) => {
    const counts = new Map(tally.options.map(o => [o.key, o.count]));
    const right = new Set(correctKeys);
    card.querySelector("[data-by-answer]").replaceChildren(...options.map(option => {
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
  };

  // The page of the same address (the language, the ?src= of the link), rendered after the answer.
  const refreshTotals = async () => {
    const response = await fetch(location.href, { cache: "no-store", credentials: "same-origin" });
    if (!response.ok) return;
    const fresh = new DOMParser().parseFromString(await response.text(), "text/html");
    for (const current of document.querySelectorAll("[data-live]")) {
      const replacement = fresh.querySelector(`[data-live="${current.dataset.live}"]`);
      if (replacement) current.replaceWith(document.importNode(replacement, true));
    }
  };

  document.addEventListener("dotdojo-answer", async event => {
    const { tally, options, correctKeys } = event.detail || {};
    if (!tally) return;

    showByAnswer(tally, options, correctKeys);
    try {
      await refreshTotals();
    } catch {
      // The totals stay those of the page as loaded; the detail by answer is already on screen.
    }

    card.querySelector("[data-detail-note]").hidden = true;
    card.querySelector("[data-detail]").hidden = false;
  });
})();
