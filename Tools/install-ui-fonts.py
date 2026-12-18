"""Install the unmodified OFL typefaces and their licenses into Unity's local Resources."""
from pathlib import Path
from urllib.request import urlopen


ROOT = Path(__file__).resolve().parents[1] / "Assets/Plugins/Typography/Resources/Type"
GOOGLE = "google/fonts/f8656d9819bfc7754f09a597410c58825a5efcfc/ofl"
NOTO = "notofonts/noto-fonts/ffebf8c1ee449e544955a7e813c54f9b73848eac"
CJK = "notofonts/noto-cjk/f8d157532fbfaeda587e826d4cd5b21a49186f7c/Sans"


def install(source, name=None):
    """Leave Unity's metadata and any identical file in place on repeat installs."""
    target = ROOT / (name or Path(source).name)
    with urlopen(f"https://raw.githubusercontent.com/{source}", timeout=60) as response:
        data = response.read()
    if target.suffix == ".txt":
        valid = b"SIL OPEN FONT LICENSE" in data.upper()
    else:
        valid = data[:4] in (b"OTTO", b"\x00\x01\x00\x00")
    if not valid:
        raise ValueError(f"Unexpected font or license data for {target.name}")
    if not target.exists() or target.read_bytes() != data:
        target.write_bytes(data)
    print(target.name)


if __name__ == "__main__":
    ROOT.mkdir(parents=True, exist_ok=True)
    for family, face in (("oleoscript", "OleoScript-Bold"), ("barlow", "Barlow-ExtraBold"),
                         ("kanit", "Kanit-Bold")):
        install(f"{GOOGLE}/{family}/OFL.txt", f"{family}-OFL.txt")
        install(f"{GOOGLE}/{family}/{face}.ttf")
    install(f"{NOTO}/LICENSE", "Noto-OFL.txt")
    install(f"{NOTO}/hinted/ttf/NotoSans/NotoSans-Bold.ttf")
    install(f"{CJK}/LICENSE", "NotoCJK-OFL.txt")
    for region in ("JP", "KR", "SC", "TC"):
        install(f"{CJK}/SubsetOTF/{region}/NotoSans{region}-Bold.otf")
