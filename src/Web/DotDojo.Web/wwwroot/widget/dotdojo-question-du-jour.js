/*
 * DotDojo — question of the day, variant B: a native web component, no framework, no build step.
 * Usage on any page:
 *   <script src="https://<dotdojo>/_content/DotDojo.Web/widget/dotdojo-question-du-jour.js" defer></script>
 *   <dotdojo-question-du-jour lang="fr"></dotdojo-question-du-jour>
 * Texts from the API are only ever set through textContent: nothing from the network becomes HTML.
 */
(() => {
  const script = document.currentScript;
  const origin = new URL(script ? script.src : location.href).origin;

  const words = {
    fr: { title: "Question du jour", check: "Valider", right: "Bonne réponse", yours: "Ta réponse",
          correct: "✔ Correct", review: "✘ À revoir", more: "Fais un kata complet sur DotDojo →", failed: "Question indisponible." },
    en: { title: "Question of the day", check: "Check", right: "Right answer", yours: "Your answer",
          correct: "✔ Correct", review: "✘ To review", more: "Do a full kata on DotDojo →", failed: "Question unavailable." }
  };

  const dots = { Junior: "●○○○", Medior: "●●○○", Senior: "●●●○", Expert: "●●●●" };

  const css = `
    :host { display: block; max-width: 380px; font: 15px/1.45 Inter, system-ui, sans-serif; color: #292721; }
    .card { border: 3px solid #292721; border-radius: 16px; background: #fff; box-shadow: 6px 6px 0 #292721; overflow: hidden; }
    header { display: flex; align-items: center; gap: 10px; padding: 12px 16px; background: #D9D8B8; border-bottom: 3px solid #292721; }
    header img { width: 28px; height: 28px; }
    header strong { font-weight: 900; }
    .level { margin-left: auto; font-size: 12px; font-weight: 700; color: #fff; background: #292721; border-radius: 20px; padding: 2px 10px; white-space: nowrap; }
    .body { padding: 14px 16px 16px; }
    .statement { font-weight: 800; margin: 0 0 12px; }
    button.option { display: flex; gap: 10px; align-items: flex-start; width: 100%; margin: 0 0 8px; padding: 8px 10px;
      border: 2px solid #292721; border-radius: 10px; background: #fff; font: inherit; font-weight: 600; text-align: left; cursor: pointer; }
    button.option[aria-pressed="true"] { background: #BCDBE7; }
    .key { flex: 0 0 24px; height: 24px; border: 2px solid #292721; border-radius: 50%; display: grid; place-items: center; font-weight: 900; font-size: 13px; }
    .right { background: #B8E5DE !important; } .right .key { background: #00A388; color: #fff; }
    .wrong { background: #EBC2C9 !important; } .wrong .key { background: #B8253D; color: #fff; }
    .mark { display: block; font-weight: 800; font-size: 13px; }
    .check { padding: 8px 16px; border: 3px solid #292721; border-radius: 10px; background: #117EAB; color: #fff; font: inherit; font-weight: 800; cursor: pointer; }
    .verdict { font-weight: 800; margin: 10px 0 4px; }
    .explanation { font-size: 13px; margin: 0 0 10px; }
    a { color: #117EAB; font-weight: 700; font-size: 13px; text-decoration: none; }
    button:disabled { cursor: default; color: inherit; }`;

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
      root.append(el("style", null, css));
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
      body.append(el("p", "statement", question.statement));

      const chosen = new Set();
      const buttons = question.options.map(option => {
        const button = el("button", "option");
        button.type = "button";
        button.setAttribute("aria-pressed", "false");
        const text = el("span", null, option.text);
        button.append(el("span", "key", option.key), text);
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
        body.append(el("p", "verdict", isRight ? t.correct : t.review), el("p", "explanation", question.explanation));
        const more = body.appendChild(el("a", null, t.more));
        more.href = `${origin}/${language === "en" ? "en/" : ""}katas/new/${encodeURIComponent(question.themeCode)}`;
      };
    }
  }

  if (!customElements.get("dotdojo-question-du-jour")) {
    customElements.define("dotdojo-question-du-jour", QuestionOfTheDay);
  }
})();
