"""Restore only the additional v0.12 Blender inputs. Default to offline verification."""
import argparse
from hashlib import sha256
import json
from pathlib import Path
from urllib.request import Request, urlopen
from zipfile import ZipFile

root = Path(__file__).resolve().parent
cache = root / "build" / "textures"


def ensure(path, data, download):
    if path.exists():
        if path.read_bytes() != data:
            raise ValueError(f"Local file differs, refusing to overwrite {path}")
    elif download:
        path.parent.mkdir(exist_ok=True, parents=True)
        with path.open("xb") as dst:
            dst.write(data)
    else:
        raise FileNotFoundError(path)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--download", action="store_true", help="Fetch missing files")
    args = parser.parse_args()
    sources = json.loads((root / "photo-sources.json").read_text())
    for name, (expected, url) in sources.items():
        path = (cache / name).resolve()
        if not path.is_relative_to(cache) or not url.startswith("https://"):
            raise ValueError(name)
        if not path.exists() and args.download:
            req = Request(url, headers={"User-Agent": "SPECTRE offline asset preparation/0.12"})
            with urlopen(req, timeout=90) as response:
                data = response.read()
            if sha256(data).hexdigest() != expected:
                raise ValueError(f"Unexpected download for {name}")
            ensure(path, data, True)
        if sha256(path.read_bytes()).hexdigest() != expected:
            raise ValueError(f"Unexpected local content for {name}")
        if path.suffix == ".zip":
            with ZipFile(path) as archive:
                for src, dest in [("Color", "Diffuse"), ("NormalGL", "nor_gl"), ("Roughness", "rough")]:
                    data = archive.read(f"{path.stem}_2K-JPG_{src}.jpg")
                    ensure(cache / f"{path.stem}-{dest}.jpg", data, args.download)
    print(f"Verified {len(sources)} v0.12 inputs and extracted scan maps")


if __name__ == "__main__":
    main()
