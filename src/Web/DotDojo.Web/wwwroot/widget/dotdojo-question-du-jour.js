/*
 * DotDojo — question of the day, variant B: a native web component, no framework, no build step.
 * Usage on any page:
 *   <script src="https://<dotdojo>/_content/DotDojo.Web/widget/dotdojo-question-du-jour.js" defer></script>
 *   <dotdojo-question-du-jour lang="fr"></dotdojo-question-du-jour>
 * Texts from the API are only ever set through textContent: nothing from the network becomes HTML.
 * Once the visitor has answered, the answer is counted, anonymously and once per loaded question
 * (POST /api/widget/answer, no cookie), and a "dotdojo-answer" event carries the totals of the day to the host page.
 * The host page may set a few custom properties on the element: --dotdojo-ink, --dotdojo-paper, --dotdojo-head,
 * --dotdojo-accent, --dotdojo-font and --dotdojo-radius.
 */
(() => {
  const script = document.currentScript;
  const origin = new URL(script ? script.src : location.href).origin;

  const words = {
    fr: { title: "Question du jour", check: "Valider", right: "Bonne réponse", yours: "Ta réponse",
          correct: "✔ Correct", review: "✘ À revoir", more: "Un kata complet sur ce thème →", failed: "Question indisponible.",
          count: n => `${n} réponses` },
    en: { title: "Question of the day", check: "Check", right: "Right answer", yours: "Your answer",
          correct: "✔ Correct", review: "✘ To review", more: "A full kata on this theme →", failed: "Question unavailable.",
          count: n => `${n} answers` }
  };

  // The texts of the questions come with ordinary spaces: in French, the one before ? ! ; : % (ending a word) or
  // inside « » becomes a no-break space, so that the mark never starts a line. Same rule as Typography.cs.
  const noBreak = String.fromCharCode(0xa0);
  const typeset = (text, language) => language !== "fr" ? text : text
    .replace(/[ \xA0]([?!;:%])(?=\s|$|[)»"'.,])/g, `${noBreak}$1`)
    .replace(/« /g, `«${noBreak}`)
    .replace(/ »/g, `${noBreak}»`);

  const dots = { Junior: "●○○○", Medior: "●●○○", Senior: "●●●○", Expert: "●●●●" };

  // Styles in a file next to this script, never inline: a host page with a strict Content-Security-Policy allows
  // this origin in style-src, img-src, script-src and connect-src, and needs no 'unsafe-inline'.
  const stylesheet = `${origin}/_content/DotDojo.Web/widget/dotdojo-question-du-jour.css`;

  const el = (tag, className, text) => {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined) node.textContent = text;
    return node;
  };

  class QuestionOfTheDay extends HTMLElement {
    async connectedCallback() {
      if (this.shadowRoot) return;
      const language = this.getAttribute("lang") === "en" ? "en" : "fr";
      const t = words[language];
      const root = this.attachShadow({ mode: "open" });
      const link = el("link");
      link.rel = "stylesheet";
      link.href = stylesheet;
      root.append(link);
      const card = root.appendChild(el("div", "card"));

      let question;
      try {
        const response = await fetch(`${origin}/api/widget/question-of-the-day?lang=${language}`);
        if (!response.ok) throw new Error(String(response.status));
        question = await response.json();
      } catch {
        card.append(el("div", "body", t.failed));
        return;
      }

      const header = card.appendChild(el("header"));
      const logo = header.appendChild(el("img"));
      logo.src = `${origin}/_content/DotDojo.Web/dotdojo-ceinture-noire.svg`;
      logo.alt = "";
      header.append(el("strong", null, t.title), el("span", "level", `${question.level} ${dots[question.level] || ""}`));

      const body = card.appendChild(el("div", "body"));
      body.append(el("p", "statement", typeset(question.statement, language)));
      // How many answers a question with several expects ("2 réponses"), never which.
      if (question.hasSeveralAnswers) body.append(el("p", "count", t.count(question.correctKeys.length)));

      const chosen = new Set();
      // The options arrive shuffled; the letter shown is the position, the key stays the answer.
      const buttons = question.options.map((option, position) => {
        const button = el("button", "option");
        button.type = "button";
        button.setAttribute("aria-pressed", "false");
        const text = el("span", null, typeset(option.text, language));
        button.append(el("span", "key", String.fromCharCode(65 + position)), text);
        button.addEventListener("click", () => {
          if (!question.hasSeveralAnswers) {
            chosen.clear();
            chosen.add(option.key);
            correct();
            return;
          }
          chosen.has(option.key) ? chosen.delete(option.key) : chosen.add(option.key);
          button.setAttribute("aria-pressed", String(chosen.has(option.key)));
          check.disabled = chosen.size === 0;
        });
        body.append(button);
        return { option, button, text };
      });

      const check = el("button", "check", t.check);
      check.type = "button";
      check.disabled = true;
      check.addEventListener("click", () => correct());
      if (question.hasSeveralAnswers) body.append(check);

      // The verdict is said in words and with a mark, never with colour alone (docs/reference/interface.md).
      const correct = () => {
        const right = new Set(question.correctKeys);
        for (const { option, button, text } of buttons) {
          button.disabled = true;
          if (right.has(option.key)) {
            button.classList.add("right");
            text.append(el("span", "mark", `✔ ${t.right}`));
          } else if (chosen.has(option.key)) {
            button.classList.add("wrong");
            text.append(el("span", "mark", `✘ ${t.yours}`));
          }
        }
        check.remove();
        const isRight = chosen.size === right.size && [...chosen].every(key => right.has(key));
        body.append(el("p", "verdict", isRight ? t.correct : t.review), el("p", "explanation", typeset(question.explanation, language)));
        const more = body.appendChild(el("a", null, t.more));
        more.href = `${origin}/${language === "en" ? "en/" : ""}katas/new/${encodeURIComponent(question.themeCode)}`;
        count();
      };

      // The anonymous counter: the day, the question and the keys chosen, nothing about the visitor. The server names
      // the source from the Origin of the call; the "source" attribute only matters on DotDojo's own page (?src=).
      let counted = false;
      const count = async () => {
        if (counted) return;
        counted = true;
        let tally = null;
        try {
          const response = await fetch(`${origin}/api/widget/answer`, {
            method: "POST",
            credentials: "omit",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
              questionId: question.id,
              date: question.day,
              option: [...chosen].sort().join(","),
              source: this.getAttribute("source") || undefined
            })
          });
          if (response.ok) tally = await response.json();
        } catch {
          // Not counted: the correction is already on screen and nothing else depends on it.
        }
        this.dispatchEvent(new CustomEvent("dotdojo-answer", {
          bubbles: true,
          composed: true,
          detail: {
            tally,
            correctKeys: question.correctKeys,
            options: buttons.map(({ option }, position) => ({ key: option.key, letter: String.fromCharCode(65 + position) }))
          }
        }));
      };
    }
  }

  if (!customElements.get("dotdojo-question-du-jour")) {
    customElements.define("dotdojo-question-du-jour", QuestionOfTheDay);
  }
})();
