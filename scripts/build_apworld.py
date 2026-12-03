"""Build the distributable Archipelago world package from the source tree."""

from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / "apworld" / "KingdomTwoCrowns"
OUTPUT = ROOT / "dist" / "KingdomTwoCrowns.apworld"


def main() -> None:
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    with ZipFile(OUTPUT, "w", ZIP_DEFLATED) as package:
        for source_file in sorted(SOURCE.glob("*.py")):
            package.write(source_file, Path("KingdomTwoCrowns") / source_file.name)
    print(OUTPUT)


if __name__ == "__main__":
    main()
