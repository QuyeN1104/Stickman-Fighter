"""Deterministic sprite normalization, alpha matte cleanup, and QA gating."""
import argparse
import json
import subprocess
import sys
from collections import deque
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ASSET_REPORT = ROOT / ".agents/skills/create-game-assets/scripts/asset_report.py"


def color_dist(c1, c2):
    return ((c1[0] - c2[0]) ** 2 + (c1[1] - c2[1]) ** 2 + (c1[2] - c2[2]) ** 2) ** 0.5


def remove_solid_backdrop(img: Image.Image, tolerance: float = 28.0) -> Image.Image:
    """Flood-fill remove uniform exterior background if image lacks real transparency."""
    rgba = img.convert("RGBA")
    w, h = rgba.size
    px = rgba.load()

    edge_alphas = [px[x, 0][3] for x in range(w)] + [px[x, h - 1][3] for x in range(w)]
    if sum(1 for a in edge_alphas if a < 10) > len(edge_alphas) * 0.7:
        return rgba

    bg = px[0, 0]
    visited = set()
    queue = deque()
    for x in range(w):
        queue.append((x, 0))
        queue.append((x, h - 1))
    for y in range(h):
        queue.append((0, y))
        queue.append((w - 1, y))

    while queue:
        x, y = queue.popleft()
        if (x, y) in visited or x < 0 or x >= w or y < 0 or y >= h:
            continue
        visited.add((x, y))
        r, g, b, a = px[x, y]
        dist = color_dist((r, g, b), bg[:3])
        if dist <= tolerance:
            px[x, y] = (r, g, b, 0)
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if (nx, ny) not in visited:
                    queue.append((nx, ny))
        elif dist <= tolerance * 1.6:
            alpha_scale = (dist - tolerance) / (tolerance * 0.6)
            px[x, y] = (r, g, b, int(a * min(1.0, max(0.0, alpha_scale))))

    return rgba


def normalize_sprite(src_path: Path, dst_path: Path, size: int, margin_ratio: float = 0.08):
    raw = Image.open(src_path)
    clean = remove_solid_backdrop(raw)

    bbox = clean.getbbox()
    if bbox is None:
        raise RuntimeError(f"Sprite {src_path} is completely transparent after cleanup!")

    cropped = clean.crop(bbox)
    cw, ch = cropped.size
    inner_max = int(size * (1.0 - margin_ratio * 2.0))
    scale = min(inner_max / cw, inner_max / ch)
    new_w = max(1, int(round(cw * scale)))
    new_h = max(1, int(round(ch * scale)))
    resized = cropped.resize((new_w, new_h), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    paste_x = (size - new_w) // 2
    paste_y = (size - new_h) // 2
    canvas.paste(resized, (paste_x, paste_y), resized)

    dst_path.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(dst_path, "PNG")


def run_qa(dst_path: Path, size: int) -> dict:
    cmd = [
        sys.executable, str(ASSET_REPORT), str(dst_path),
        "--expect-size", f"{size}x{size}",
        "--require-alpha",
        "--json"
    ]
    res = subprocess.run(cmd, capture_output=True, text=True)
    if res.returncode != 0:
        raise RuntimeError(f"Asset QA failed for {dst_path}:\n{res.stdout}\n{res.stderr}")
    return json.loads(res.stdout)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--src", required=True, help="Staging image path")
    parser.add_argument("--dst", required=True, help="Destination Unity sprite PNG path")
    parser.add_argument("--size", type=int, default=128, help="Target square size (128 or 256)")
    args = parser.parse_args()

    src = Path(args.src)
    dst = Path(args.dst)
    normalize_sprite(src, dst, args.size)
    report = run_qa(dst, args.size)
    print(f"QA PASS: {dst} ({args.size}x{args.size}, alpha verified)")
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()
