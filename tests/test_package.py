"""Check the published pet and optionally a local rebuild without network access."""

import json
import unittest
from io import BytesIO
from pathlib import Path
from zipfile import ZipFile

from PIL import Image, ImageChops, ImageOps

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
        for name, size, count in [
            ("clap", (240, 320), 167),
            ("talk", (240, 240), 226),
            ("dance", (320, 424), 120),
        ]:
            with (
                self.subTest(clip=name),
                Image.open(ROOT / f"assets/{name}.gif") as source,
            ):
                self.assertEqual(source.size, size)
                self.assertEqual(source.n_frames, count)

    def test_direction_and_landing(self):
        with Image.open(PET / "spritesheet.png") as sheet:

            def cell(row, column):
                x, y = column * 192, row * 208
                return sheet.crop((x, y, x + 192, y + 208))

            for i in range(8):
                self.assertEqual(
                    ImageOps.mirror(cell(1, i)).tobytes(), cell(2, i).tobytes()
                )
            ground = cell(0, 0).getbbox()[3]
            jump = [cell(4, j).getbbox()[3] for j in range(5)]
            self.assertEqual(jump[0], ground)
            self.assertEqual(jump[4], ground)
            self.assertLessEqual(jump[2], ground - 20)
            self.assertEqual(jump, jump[::-1])

    def test_padding(self):
        with Image.open(PET / "spritesheet.png") as sheet:
            for r, count in enumerate(COUNTS):
                for j in range(count):
                    x, y = j * 192, r * 208
                    box = sheet.crop((x, y, x + 192, y + 208)).getbbox()
                    self.assertIsNotNone(box)
                    lft, top, right, bottom = box
                    self.assertGreaterEqual(min(lft, top, 192 - right, 208 - bottom), 3)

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
