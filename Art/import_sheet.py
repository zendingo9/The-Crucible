"""Optional reimport from a supplied art sheet. Reads no game files."""
from pathlib import Path
import sys
from PIL import Image

regions = {
    "Path": (14,8,506,1003),
    "Cinderbrand": (1130,41,144,138),
    "Quench": (1348,41,150,138),
    "Hearth": (1348,237,149,139),
    "Temper": (1130,237,146,139),
    "ObsidianCore": (1350,433,139,128),
    "Prominence": (1130,433,143,128),
    "Anneal": (1350,619,139,123),
    "CrimsonLance": (1131,619,142,123),
    "Blackglass": (1132,799,144,135),
    "Caldera": (1348,799,142,135),
}
if __name__ == "__main__":
    with Image.open(sys.argv[1]) as sheet:
        if sheet.size != (1536, 1024):
            raise ValueError("Expected a 1536 x 1024 sheet.")
        dest = Path(__file__).resolve().parents[1]/"Build/Mod/Textures/Crucible"
        dest.mkdir(parents=True, exist_ok=True)
        for name, (x, y, w, h) in regions.items():
            sheet.crop((x, y, x+w, y+h)).save(dest/(name+".png"))
