"""Measure the two variants of the question-of-the-day widget from a host page on another origin (ADR 0008).

Needs a running DotDojo (ideally a Release publish, where WebAssembly is trimmed) whose Widget:AllowedOrigins
contains http://127.0.0.1:5300, and Playwright for Python with Chromium:
    python3 tools/measure-widget.py http://127.0.0.1:5199 [runs] [--mobile]
Each run opens a fresh browser context (empty cache), then reloads once (warm cache). --mobile throttles the
network like Chrome's "Fast 3G" preset (150 ms latency, 1.6 Mbit/s down, 750 kbit/s up).
"""
import functools
import http.server
import pathlib
import statistics
import sys
import threading

from playwright.sync_api import sync_playwright

DOTDOJO = sys.argv[1].rstrip("/") if len(sys.argv) > 1 else "http://127.0.0.1:5199"
RUNS = int(sys.argv[2]) if len(sys.argv) > 2 and sys.argv[2].isdigit() else 5
MOBILE = "--mobile" in sys.argv
HOST_PORT = 5300
HOST_DIR = pathlib.Path(__file__).parent / "widget-host"


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def serve_host_page():
    handler = functools.partial(QuietHandler, directory=str(HOST_DIR))
    server = http.server.ThreadingHTTPServer(("127.0.0.1", HOST_PORT), handler)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    return server


def load(page, variant):
    """Milliseconds until the first option shows, bytes and requests from DotDojo."""
    transferred = {"bytes": 0, "requests": 0}

    def count(request):
        if request.url.startswith(DOTDOJO):
            sizes = request.sizes()
            transferred["bytes"] += sizes["responseBodySize"] + sizes["responseHeadersSize"]
            transferred["requests"] += 1

    page.on("requestfinished", count)
    page.goto(f"http://127.0.0.1:{HOST_PORT}/index.html?variant={variant}&dotdojo={DOTDOJO}")
    selector = ".dd-option" if variant == "a" else "button.option"
    page.wait_for_selector(selector, timeout=120000)
    elapsed = page.evaluate("performance.now()")
    page.wait_for_load_state("networkidle")
    page.remove_listener("requestfinished", count)
    return elapsed, transferred["bytes"], transferred["requests"]


def main():
    server = serve_host_page()
    results = {}
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        for variant in ("b", "a"):
            cold, warm = [], []
            for _ in range(RUNS):
                context = browser.new_context()
                page = context.new_page()
                if MOBILE:
                    cdp = context.new_cdp_session(page)
                    cdp.send("Network.enable")
                    cdp.send("Network.emulateNetworkConditions", {
                        "offline": False, "latency": 150,
                        "downloadThroughput": 1.6 * 1024 * 1024 / 8, "uploadThroughput": 750 * 1024 / 8})
                cold.append(load(page, variant))
                warm.append(load(page, variant))
                context.close()
            results[variant] = (cold, warm)
        browser.close()
    server.shutdown()

    print(f"DotDojo {DOTDOJO}, {RUNS} runs, {'Fast 3G' if MOBILE else 'no throttling'}, median values")
    print("variant | cold: ms to question | cold: KB from DotDojo | cold: requests | warm: ms | warm: KB")
    for variant, (cold, warm) in results.items():
        print(
            f"{variant.upper()} | {statistics.median(c[0] for c in cold):.0f}"
            f" | {statistics.median(c[1] for c in cold) / 1024:.0f}"
            f" | {statistics.median(c[2] for c in cold):.0f}"
            f" | {statistics.median(w[0] for w in warm):.0f}"
            f" | {statistics.median(w[1] for w in warm) / 1024:.0f}")


if __name__ == "__main__":
    main()
