"""Validate UI-only polish artifacts without executing Unity or gameplay."""
from pathlib import Path
import re
import struct

root = Path(__file__).resolve().parents[1]
folder = root / "Assets/UIReview/Polish"
forbidden = []
for path in (root / "Assets/StickFighter").rglob("*.cs.meta"):
    forbidden.append(re.search(r"^guid: (\w+)$", path.read_text(), re.M).group(1))

for name in ("SimpleEditor", "AdvancedEditor", "Battle"):
    path = folder / (name + ".prefab")
    text = path.read_text()
    assert all("guid: " + guid not in text for guid in forbidden), path
    assert "UI REVIEW" not in text and "Layouts and sample data only" not in text
    if name == "Battle":
        assert "m_Name: Sparring exchange" in text, "Fighters and contact art must share a responsive group"
    objects = dict(re.findall(r"^--- !u!\d+ &(-?\d+)\n(.*?)(?=^--- !u!|\Z)", text, re.M | re.S))
    rects = {}
    for body in objects.values():
        if body.startswith("RectTransform:"):
            owner = re.search(r"m_GameObject: \{fileID: (\d+)\}", body).group(1)
            size = re.search(r"m_SizeDelta: \{x: ([\d.-]+), y: ([\d.-]+)\}", body)
            rects[owner] = tuple(map(float, size.groups()))
    for body in objects.values():
        if "::UnityEngine.UI.Button" in body:
            owner = re.search(r"m_GameObject: \{fileID: (\d+)\}", body).group(1)
            assert min(rects[owner]) >= 48, (name, "undersized button", rects[owner])

for name, expected in {
    "SimpleEditor": (1600, 900), "AdvancedEditor": (1600, 900),
    "Battle": (1600, 900), "SimpleEditor-tablet": (1600, 1200),
    "Battle-wide": (2340, 1080),
}.items():
    data = (root / "output/polish-review" / (name + ".png")).read_bytes()
    assert data[:8] == b"\x89PNG\r\n\x1a\n"
    assert struct.unpack(">II", data[16:24]) == expected, name
    assert len(data) > 20000, (name, "unexpectedly empty capture")

settings = (root / "ProjectSettings/EditorBuildSettings.asset").read_text()
assert "UIReview/Polish" not in settings, "Proposal must not replace the game's entry"
print("Passed: 3 presentation-only prefabs, buttons >=48 units, 5 correctly sized captures; no gameplay scripts or build entry added.")
