"""Serve a release ZIP's extracted root locally and sample Unity's own game-frame metrics."""
import argparse
import functools
import json
import statistics
import threading
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

from playwright.sync_api import sync_playwright


class QuietFiles(SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def benchmark(root, output):
    folder = root.resolve()
    if not (folder / "index.html").is_file():
        raise ValueError("Expected an extracted Unity web build")
    output.mkdir(parents=True, exist_ok=True)
    server = ThreadingHTTPServer(("127.0.0.1", 0), functools.partial(QuietFiles, directory=str(folder)))
    server.daemon_threads = True
    threading.Thread(target=server.serve_forever, daemon=True).start()
    try:
        with sync_playwright() as api:
            browser = api.chromium.launch(channel="chrome", headless=True,
                args=["--enable-gpu", "--use-angle=d3d11", "--disable-background-timer-throttling",
                      "--disable-renderer-backgrounding", "--mute-audio"])
            page = browser.new_page(viewport={"width":960, "height":540}, device_scale_factor=1)
            logs, samples, painted = [], [], []
            page.on("console", lambda msg: logs.append(f"{msg.type}: {msg.text}"))
            page.on("pageerror", lambda error: logs.append("pageerror: " + str(error)))
            def expose_metrics(route):
                response = route.fetch()
                html = response.text()
                key = ".then((unityInstance) => {"
                if key not in html:
                    raise RuntimeError("Unsupported Unity HTML template")
                route.fulfill(response=response, body=html.replace(key, key + "window.measuredGame = unityInstance;", 1))
            page.route("**/index.html", expose_metrics)
            try:
                page.goto(f"http://127.0.0.1:{server.server_port}/index.html", wait_until="load")
                page.wait_for_function("window.measuredGame && window.measuredGame.GetMetricsInfo().fps > 0", timeout=150000)
                page.wait_for_timeout(1200)
                canvas = page.locator("#unity-canvas")
                canvas.screenshot(path=str(output / "menu.png"))
                # Check both language entries on the same Web player before sampling combat.
                canvas.click(position={"x":905, "y":26})
                page.wait_for_timeout(350)
                canvas.screenshot(path=str(output / "menu-zh.png"))
                canvas.click(position={"x":905, "y":26})
                page.wait_for_timeout(350)
                canvas.click(position={"x":314, "y":248})
                box = canvas.bounding_box()
                page.mouse.move(box["x"]+760, box["y"]+280)
                page.mouse.down()
                page.wait_for_timeout(2500)
                canvas.screenshot(path=str(output / "playing.png"))
                gpu = canvas.evaluate("""el => {
                    const gl = el.getContext('webgl2');
                    const ext = gl.getExtension('WEBGL_debug_renderer_info');
                    return ext ? gl.getParameter(ext.UNMASKED_RENDERER_WEBGL) : gl.getParameter(gl.RENDERER);
                }""")
                # Count distinct browser frames in which Unity submitted draw calls. This
                # independently checks the engine's smoothed FPS during the same inputs.
                page.evaluate("""() => {
                    let dirty = false, count = 0, last = performance.now();
                    const proto = WebGL2RenderingContext.prototype;
                    for (const name of ['drawArrays','drawElements','drawArraysInstanced','drawElementsInstanced']) {
                        const original = proto[name];
                        proto[name] = function (...args) {
                            dirty = true;
                            return original.apply(this, args);
                        };
                    }
                    function presented() {
                        if (dirty) { count++; dirty = false; }
                        requestAnimationFrame(presented);
                    }
                    requestAnimationFrame(presented);
                    window.sampleRenderedFrames = () => {
                        const now = performance.now(), fps = 1000 * count / (now - last);
                        count = 0; last = now;
                        return fps;
                    };
                }""")
                for second in range(24):
                    key = ["a", "w", "d", "s"][(second // 2) % 4]
                    page.keyboard.down(key)
                    if second % 3 == 1:
                        page.keyboard.press("e")
                    page.wait_for_timeout(1000)
                    page.keyboard.up(key)
                    samples.append(page.evaluate("window.measuredGame.GetMetricsInfo().movingAverageFps"))
                    painted.append(page.evaluate("window.sampleRenderedFrames()"))
                page.mouse.up()
                canvas.screenshot(path=str(output / "last.png"))
                if any(x <= 0 for x in samples):
                    raise RuntimeError("Unity returned an invalid frame sample")
                report = dict(browser=browser.version, renderer=gpu, canvas=[int(box["width"]),int(box["height"])],
                              samples=samples, mean=statistics.mean(samples), median=statistics.median(samples),
                              minimum=min(samples), maximum=max(samples), rendered_fps=painted,
                              rendered_mean=statistics.mean(painted), rendered_min=min(painted))
                (output / "metrics.json").write_text(json.dumps(report, indent=2), encoding="utf8")
                print(json.dumps(report))
            finally:
                (output / "browser.log").write_text("\n".join(logs), encoding="utf8")
                browser.close()
    finally:
        server.shutdown()
        server.server_close()


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("web_root", type=Path)
    p.add_argument("result_folder", type=Path)
    a = p.parse_args()
    benchmark(a.web_root, a.result_folder)
