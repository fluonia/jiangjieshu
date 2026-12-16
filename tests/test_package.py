"""Check the published pet and optionally a local rebuild without network access."""

import json
import unittest
from io import BytesIO
from pathlib import Path
from zipfile import ZipFile

from PIL import Image, ImageChops

ROOT = Path(__file__).resolve().parents[1]
PET = ROOT / "pets" / "xiaoya"
COUNTS = (6, 8, 8, 4, 5, 8, 6, 6, 6)


class PackageTests(unittest.TestCase):
    def test_metadata(self):
        data = json.loads((PET / "pet.json").read_text(encoding="utf-8"))
        self.assertEqual(data["id"], PET.name)
        self.assertEqual(data["displayName"], "讲解鼠")
        self.assertEqual(data["spritesheetPath"], "spritesheet.png")

    def test_source(self):
        with Image.open(ROOT / "assets/source.gif") as source:
            self.assertEqual(source.size, (300, 301))
            self.assertEqual(source.n_frames, 107)

    def test_cells(self):
        with Image.open(PET / "spritesheet.png") as sheet:
            self.assertEqual(sheet.size, (1536, 1872))
            self.assertEqual(sheet.mode, "RGBA")
            for r, count in enumerate(COUNTS):
                seen = set()
                for j in range(8):
                    x, y = j * 192, r * 208
                    frame = sheet.crop((x, y, x + 192, y + 208))
                    with self.subTest(row=r, column=j):
                        self.assertEqual(
                            bool(frame.getchannel("A").getbbox()), j < count
                        )
                        if j < count:
                            seen.add(frame.tobytes())
                self.assertGreater(len(seen), 1)

    def test_zip(self):
        with ZipFile(ROOT / "jiangjieshu.zip") as archive:
            self.assertIsNone(archive.testzip())
            self.assertCountEqual(
                archive.namelist(), ["xiaoya/pet.json", "xiaoya/spritesheet.png"]
            )
            for name in archive.namelist():
                self.assertEqual(
                    archive.read(name), (ROOT / "pets" / name).read_bytes()
                )

    @unittest.skipUnless(
        (ROOT / "build/jiangjieshu.zip").exists(), "Run scripts/build.ps1 first"
    )
    def test_rebuild(self):
        with ZipFile(ROOT / "build/jiangjieshu.zip") as archive:
            self.assertEqual(
                archive.read("xiaoya/pet.json"), (PET / "pet.json").read_bytes()
            )
            with Image.open(BytesIO(archive.read("xiaoya/spritesheet.png"))) as actual:
                with Image.open(PET / "spritesheet.png") as expected:
                    self.assertEqual(actual.size, expected.size)
                    diff = ImageChops.difference(actual, expected)
                    self.assertTrue(
                        all(band.getbbox() is None for band in diff.split())
                    )


if __name__ == "__main__":
    unittest.main()
