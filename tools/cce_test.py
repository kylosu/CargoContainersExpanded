"""Cargo Containers Expanded in-game tests: a thin wrapper around the shared launcher.

  python tools/cce_test.py run <batch|run-all> [--seed N] [--timeout S] [--quit-on-finish | --keep-open]
  python tools/cce_test.py close-session | latest | release-check | install-dev | remove-dev
  python tools/cce_test.py guide [authoring|recipes|beds|placement|measurements|environment|maintaining]
  python tools/cce_test.py run <batch> --record [--show-ui] [--ffmpeg PATH]

The harness and launcher live in E:/Coding/Rimworld/RimWorldDevTests (README.md there). This mod supplies
DevTests/ModHarness.cs, DevTests/devtests.json and the batches in DevTests/Cargo/.
"""
from pathlib import Path
import runpy
import sys

ROOT = Path(__file__).resolve().parents[1]
SHARED = ROOT.parent / "RimWorldDevTests" / "rimtest.py"

if __name__ == "__main__":
    if not SHARED.is_file():
        sys.exit(f"shared harness not found: {SHARED}")
    sys.argv = [str(SHARED), "--config", str(ROOT / "DevTests" / "devtests.json")] + sys.argv[1:]
    runpy.run_path(str(SHARED), run_name="__main__")
