#!/usr/bin/env python3
"""Vulkan regression for a deterministic STP scene with a panning Cinemachine camera.

Supply a project and an Assets-relative scene with a main camera driven in
LateUpdate. Start with a cut, then pan and change the far clip plane for 60
frames. The two providers run on private copies using the same renderer.
Requires Pillow and numpy. Run from a package installed in a replacement store.
"""
import argparse
from pathlib import Path
import shutil
import subprocess
import tempfile

import numpy as np
from PIL import Image


def capture(args, work, provider):
    root = work / provider
    project = root / "project"
    for folder in ("Assets", "ProjectSettings", "Packages"):
        shutil.copytree(args.project / folder, project / folder)
    observer = Path(__file__).with_name("StpPanObserver.cs.txt")
    with (project / "Assets" / observer.stem).open("xb") as file:
        file.write(observer.read_bytes())
    first, last = root / "first.png", root / "last.png"
    command = [
        args.engine, "run", "--project", project, "--project-data", root / "data",
        "--scene", args.scene, "--force-vulkan", "--no-watch", "--fixed-fps", "60",
        "--frames", "60", "--size", "1280x720", "--snapshot", f"1:{first}",
        "--screenshot", last, "--persistent-data-path", root / "saves",
        "--player-prefs", root / "prefs.xml", "--package-provider", "hybrid",
        "--unbound-packages", Path(__file__).resolve().parents[2],
        "--package-override", "com.unity.render-pipelines.universal=unity",
        "--package-override", "com.unity.render-pipelines.core=unity",
        "--package-override", "com.unity.visualeffectgraph=unity",
        "--package-override", f"com.unity.cinemachine={provider}",
    ]
    result = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
    if result.returncode or "compute kernel `StpTaa`" not in result.stdout:
        raise RuntimeError(f"{provider} did not complete an STP capture\n{result.stdout[-3000:]}")
    start, end = [np.asarray(Image.open(p).convert("RGB"), dtype=np.float32) for p in (first, last)]
    if end.shape != (720, 1280, 3) or np.abs(start - end).mean() < 1:
        raise AssertionError(f"{provider} needs a moving 1280x720 scene")
    messages = [line.split("[STP pan] ", 1)[1] for line in result.stdout.splitlines()
                if "[STP pan] " in line]
    print(f"{provider} render lifecycle {messages}")
    return end, messages == ["PASS"]


def check(reference, candidate):
    error = np.abs(reference[0] - candidate[0])
    height, width = error.shape[:2]
    # Include the partial row at the bottom of a 720p readback.
    worst, x, y = max((error[y:y+32, x:x+32].mean(), x, y)
                      for y in range(0, height, 32) for x in range(0, width, 32))
    mean = error.mean()
    print(f"Frame 60 RGB MAE {mean:.5f}, worst 32x32 {worst:.5f} at ({x}, {y})")
    if not reference[1] or not candidate[1]:
        raise AssertionError("Invalid camera update, cut or render history sequence")
    if mean > 0.10 or worst > 2.0:
        raise AssertionError("Cinemachine changed the temporal reconstruction")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--engine", default="unbound")
    parser.add_argument("--project", required=True, type=Path)
    parser.add_argument("--scene", required=True)
    parser.add_argument("--work-dir", required=True, type=Path)
    args = parser.parse_args()
    with tempfile.TemporaryDirectory(dir=args.work_dir.resolve()) as directory:
        work = Path(directory)
        check(capture(args, work, "unity"), capture(args, work, "unbound"))
