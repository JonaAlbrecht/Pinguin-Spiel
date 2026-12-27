"""Bereitet gescannte CC0-Oberflächen für das Spiel auf (ADR-34, Quellen in ASSET_LICENSES.md).

Je Oberfläche entstehen zwei Bilder unter Resources/Surfaces:
  <Name>_Normal.jpg  Struktur (OpenGL-Richtung, wie Unity sie erwartet)
  <Name>_Shade.jpg   nur Helligkeit, ohne eigene Farbe: hell = Palettenfarbe, dunkel Richtung Deep Blue (docs/07).
                     Unity leitet daraus beim Import auch den Glanz ab (dunkle Riefen sind rau).

Aufruf:  python tools/prepare_surfaces.py <Ordner mit den entpackten Downloads>
Erwartet dort Snow006_1K-JPG_*.jpg, Wood062_1K-JPG_*.jpg und green_metal_rust_*_1k.jpg (auch in Unterordnern).
Braucht numpy und Pillow.
"""
from __future__ import annotations

import sys
from pathlib import Path

import numpy as np
from PIL import Image

OUT = Path(__file__).resolve().parent.parent / "unity/PinguinKolonie/Assets/_Project/Resources/Surfaces"
DEEP_BLUE = np.array([0x00, 0x00, 0x28], np.float32) / 255


def load(root: Path, name: str) -> np.ndarray:
    hits = sorted(root.rglob(name))
    if not hits:
        sys.exit(f"Fehlt: {name}")
    return np.asarray(Image.open(hits[0]).convert("RGB"), np.float32) / 255


def relief(img: np.ndarray, spread: float) -> np.ndarray:
    """Helligkeit relativ zum eigenen Mittel; `spread` = wie stark eine Standardabweichung abdunkelt."""
    g = img.mean(axis=2)
    return np.clip((g - g.mean()) / g.std(), -3, 3) * spread


def save(name: str, normal: np.ndarray, bright: np.ndarray) -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    Image.fromarray((normal * 255).round().astype(np.uint8)).save(OUT / f"{name}_Normal.jpg", quality=90, subsampling=0)
    dark = (1 - np.clip(bright, 0, 1))[..., None]
    rgb = (1 - dark) + dark * DEEP_BLUE
    Image.fromarray((rgb * 255).round().astype(np.uint8)).save(OUT / f"{name}_Shade.jpg", quality=88)


def main() -> None:
    root = Path(sys.argv[1])
    snow, wood = (lambda k: load(root, f"Snow006_1K-JPG_{k}.jpg")), (lambda k: load(root, f"Wood062_1K-JPG_{k}.jpg"))
    save("Snow", snow("NormalGL"), 0.985 + relief(snow("Displacement"), 0.008) - 0.2 * (1 - snow("AmbientOcclusion")[..., 0]))
    save("Wood", wood("NormalGL"), 0.80 + relief(wood("Color"), 0.10) - 0.5 * (1 - wood("AmbientOcclusion")[..., 0]))
    save("Metal", load(root, "green_metal_rust_nor_gl_1k.jpg"), 0.95 - relief(load(root, "green_metal_rust_rough_1k.jpg"), 0.02))


if __name__ == "__main__":
    main()
