#!/usr/bin/env python3
"""Validates content/questions/*.json against docs/question-format.md.

Usage: tools/validate-questions.py [content/questions]

The allowed themes are read from the "Thèmes" table of docs/question-format.md.
Exit code 0 when every question is valid, 1 otherwise.
"""
import argparse
import json
import re
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
LEVELS = {"junior", "medior", "senior", "expert"}
TYPES = {"single", "multiple"}
STATUSES = {"draft", "published", "retired"}
KEYS = "ABCDEF"
# Options of comparable length: the right answer must not stand out by being the longest or the most detailed.
# At most 25 % longer than the longest wrong option, and the longest option at most twice the shortest, in each
# language. The questions published before the rule are listed in option-length-baseline.txt, to be rewritten; a
# listed question that now passes must leave the list, so that it only shrinks.
RIGHT_RATIO = 1.25
SPREAD_RATIO = 2.0
BASELINE = REPO / "tools" / "option-length-baseline.txt"
# A question with several answers: never junior, 5 options, 2 or 3 right ones. The questions written before the rule
# are listed in multiple-shape-baseline.txt: they are only reported, and a listed question that now passes must leave
# the list, so that it only shrinks.
MULTIPLE_OPTIONS = 5
MULTIPLE_CORRECT = {2, 3}
MULTIPLE_BASELINE = REPO / "tools" / "multiple-shape-baseline.txt"
# The screen says how many answers a question expects ("2 réponses"): the statement never does.
COUNT_RE = re.compile(
    r"\((?:choose|select|pick)\s+(?:one|two|three|four|\d)\)|\b(?:choose|select|pick)\s+(?:two|three|four|\d)\b"
    r"|\bwhich\s+(?:two|three|four|\d)\b|\b(?:two|three|four|\d)\s+(?:answers|options|statements|of the following)\b"
    r"|\((?:deux|trois|quatre|\d)\s+réponses\)|\b(?:choisis|choisir|sélectionne)\s+(?:deux|trois|quatre|\d)\b"
    r"|\b(?:quelles|lesquelles|lesquels|quels)\s+(?:deux|trois|quatre|\d)\b"
    r"|\b(?:deux|trois|quatre|\d)\s+(?:réponses|options|affirmations|propositions|des suivant)",
    re.I)
# Over the published bank, the right answer of a single question is the longest option (in English or in French, ties
# included) in at most this share of the questions: with four options, chance gives a quarter. Above it, a candidate who
# always picks the longest option would score too well.
LONGEST_SHARE = 0.30
# The order of the options can change: an explanation names the options it refutes, never their position.
POSITION_RE = re.compile(
    r"\b(first|second|third|fourth|fifth|last) option|\b(première|deuxième|troisième|quatrième|cinquième|dernière) option",
    re.I)


def load_themes(format_doc):
    """Themes listed in the 'Thèmes et familles de couleur' table."""
    text = format_doc.read_text(encoding="utf-8")
    section = re.search(r"^## Thèmes.*?(?=^## )", text, re.S | re.M)
    if not section:
        sys.exit(f"{format_doc}: section '## Thèmes' not found")
    return set(re.findall(r"`((?:dotnet|scrum)\.[a-z0-9-]+)`", section.group(0)))


def check(q, file_theme, themes):
    errors = []
    qid = q.get("id")
    theme = q.get("theme")
    if theme not in themes:
        errors.append(f"theme {theme!r} is not listed in docs/question-format.md")
    elif theme != file_theme:
        errors.append(f"theme {theme} does not match file {file_theme}.json")
    if not isinstance(qid, str) or not re.fullmatch(rf"{re.escape(str(theme))}-\d{{4}}", qid):
        errors.append(f"id {qid!r} must be <theme>-<nnnn>")
    if not isinstance(q.get("version"), int) or q["version"] < 1:
        errors.append("version must be an integer >= 1")
    if q.get("level") not in LEVELS:
        errors.append(f"level {q.get('level')!r} not in {sorted(LEVELS)}")
    if q.get("type") not in TYPES:
        errors.append(f"type {q.get('type')!r} not in {sorted(TYPES)}")
    if q.get("status") not in STATUSES:
        errors.append(f"status {q.get('status')!r} not in {sorted(STATUSES)}")

    for field in ("statement", "explanation"):
        value = q.get(field)
        if not isinstance(value, dict) or not isinstance(value.get("en"), str) or not value["en"].strip():
            errors.append(f"{field}.en is required")
        elif not isinstance(value.get("fr"), str):
            errors.append(f"{field}.fr must be a string (may be empty)")

    explanation = q.get("explanation")
    if isinstance(explanation, dict) and POSITION_RE.search(f"{explanation.get('en')} {explanation.get('fr')}"):
        errors.append("explanation refers to an option by its position; name the option instead")

    options = q.get("options")
    if not isinstance(options, list) or not 2 <= len(options) <= 6:
        errors.append("options must contain 2 to 6 items")
        options = []
    keys = [o.get("key") for o in options]
    if keys != list(KEYS[: len(options)]):
        errors.append(f"option keys must be A.. in order, got {keys}")
    for o in options:
        if not isinstance(o.get("en"), str) or not o["en"].strip() or not isinstance(o.get("fr"), str):
            errors.append(f"option {o.get('key')}: en required, fr must be a string")
    texts = [o.get("en") for o in options]
    if len(set(texts)) != len(texts):
        errors.append("duplicate option texts")

    correct = q.get("correct")
    if not isinstance(correct, list) or not correct or len(set(correct)) != len(correct):
        errors.append("correct must be a non-empty list without duplicates")
    else:
        if any(k not in keys for k in correct):
            errors.append(f"correct {correct} references unknown keys")
        if q.get("type") == "single" and len(correct) != 1:
            errors.append("single question must have exactly 1 correct key")
        if len(correct) == len(options):
            errors.append("every option is correct")

    statement = q.get("statement")
    if q.get("type") == "multiple" and isinstance(statement, dict):
        for lang in ("en", "fr"):
            if COUNT_RE.search(statement.get(lang) or ""):
                errors.append(f"statement.{lang} says how many answers to pick; the screen shows it, remove it")

    source = q.get("source")
    if source is not None and (not isinstance(source, dict) or not source.get("title")):
        errors.append("source must be {title, url}")
    return errors


def multiple_errors(q):
    """The shape of a question with several answers: never junior, 5 options, 2 or 3 right ones."""
    if q.get("type") != "multiple":
        return []
    errors = []
    if q.get("level") == "junior":
        errors.append("multiple: never at junior level")
    if len(q.get("options") or []) != MULTIPLE_OPTIONS:
        errors.append(f"multiple: {MULTIPLE_OPTIONS} options expected, got {len(q.get('options') or [])}")
    if len(q.get("correct") or []) not in MULTIPLE_CORRECT:
        errors.append(f"multiple: 2 or 3 right answers expected, got {len(q.get('correct') or [])}")
    return errors


def length_errors(q):
    """The options of one question, compared by length in each language (an empty French text is skipped)."""
    errors = []
    options = q.get("options") or []
    correct = set(q.get("correct") or [])
    for lang in ("en", "fr"):
        lengths = {o.get("key"): len(o.get(lang) or "") for o in options}
        if not lengths or not all(lengths.values()):
            continue
        right = [v for k, v in lengths.items() if k in correct]
        wrong = [v for k, v in lengths.items() if k not in correct]
        if right and wrong and max(right) > RIGHT_RATIO * max(wrong):
            errors.append(f"{lang}: the right answer is {max(right) / max(wrong):.2f} times the longest wrong one "
                          f"(at most {RIGHT_RATIO}): rewrite the options to a comparable length")
        if max(lengths.values()) > SPREAD_RATIO * min(lengths.values()):
            errors.append(f"{lang}: the longest option is {max(lengths.values()) / min(lengths.values()):.2f} times "
                          f"the shortest (at most {SPREAD_RATIO})")
    return errors


def right_is_longest(q):
    """True when, in English or in French, the right answer is at least as long as every wrong option."""
    for lang in ("en", "fr"):
        right = [len(o.get(lang, "")) for o in q["options"] if o.get("key") in q["correct"]]
        wrong = [len(o.get(lang, "")) for o in q["options"] if o.get("key") not in q["correct"]]
        if right and wrong and max(right) >= max(wrong):
            return True
    return False


def load_baseline(path=BASELINE):
    if not path.exists():
        return set()
    lines = path.read_text(encoding="utf-8").splitlines()
    return {line.strip() for line in lines if line.strip() and not line.startswith("#")}


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("folder", nargs="?", type=Path, default=REPO / "content" / "questions")
    args = parser.parse_args()
    folder = args.folder
    themes = load_themes(REPO / "docs" / "question-format.md")
    baseline = load_baseline()
    multiple_baseline = load_baseline(MULTIPLE_BASELINE)
    seen = {}
    failures = 0
    reported = 0
    total = 0
    singles = 0
    longest = 0
    for path in sorted(folder.glob("*.json")):
        try:
            questions = json.loads(path.read_text(encoding="utf-8"))
        except json.JSONDecodeError as e:
            print(f"{path.name}: invalid JSON: {e}")
            failures += 1
            continue
        if not isinstance(questions, list):
            print(f"{path.name}: root must be an array")
            failures += 1
            continue
        for i, q in enumerate(questions):
            total += 1
            label = q.get("id", f"#{i}") if isinstance(q, dict) else f"#{i}"
            errors = check(q, path.stem, themes) if isinstance(q, dict) else ["not an object"]
            if isinstance(q, dict):
                lengths = length_errors(q)
                if label not in baseline:
                    errors += lengths
                elif not lengths:
                    errors.append("options now of comparable length: remove it from tools/option-length-baseline.txt")
                shape = multiple_errors(q)
                if label not in multiple_baseline:
                    errors += shape
                elif not shape:
                    errors.append("multiple now of the expected shape: remove it from tools/multiple-shape-baseline.txt")
                else:
                    reported += 1
                    for note in shape:
                        print(f"{path.name}: {label}: note, written before the rule: {note}")
            # A true/false question has two options whose lengths say nothing: it is left out.
            if (isinstance(q, dict) and not errors and q.get("type") == "single"
                    and q.get("status") == "published" and len(q.get("options", [])) > 2):
                singles += 1
                longest += right_is_longest(q)
            if label in seen:
                errors.append(f"duplicate id, also in {seen[label]}")
            seen[label] = path.name
            for e in errors:
                print(f"{path.name}: {label}: {e}")
            failures += bool(errors)
    share = longest / singles if singles else 0
    if share > LONGEST_SHARE:
        print(f"bank: the right answer is the longest option in {share:.0%} of the published single questions "
              f"({longest} of {singles}, at most {LONGEST_SHARE:.0%}): rebalance the options")
        failures += 1
    print(f"{total} questions, {failures} invalid, {reported} multiple written before the rule; "
          f"right answer the longest option in {share:.0%} of the published single questions")
    return 1 if failures or total == 0 else 0


if __name__ == "__main__":
    sys.exit(main())
