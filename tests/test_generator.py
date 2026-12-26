import argparse
import tempfile
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "src"))
import numpy as np
from theme_generator import recolor, pe_write, generate, load_pe

def main():
    args = argparse.ArgumentParser()
    args.add_argument("--real", action="store_true", help="Generate a theme from local Windows resources in a temporary directory")
    real = args.parse_args().real
    for base in ((235, 178, 45, 255), (35, 140, 230, 255)):
        original = np.array([[base, (0,0,0,0)], [base, (255,255,255,255)]], dtype=np.uint8)
        result = recolor(original, (119,155,98), "folder")
        assert not np.array_equal(result[0,0,:3], original[0,0,:3])
        assert np.array_equal(result[...,3], original[...,3])
        assert np.array_equal(result[0,1], original[0,1])
        assert np.array_equal(result[1,1], original[1,1])
    print("PASS blue/yellow base recoloring and alpha preservation")
    with tempfile.TemporaryDirectory(prefix="FolderTone-tests-") as dir:
        root = Path(dir)
        dll = root / "fixture.dll"
        fixture = {(3,1,1033): b"example", (14,"Named group",1033): b"test"}
        pe_write(dll, fixture)
        assert load_pe(dll) == fixture
        print("PASS resource-only PE read/write")
        if real:
            theme, results = generate("BC63A5", root)
            assert len(results) == 5 and sum(item[0] for item in results) > 0
            assert (theme / "theme.ini").is_file()
            print("PASS local Windows resource generation:", [(groups,images) for groups,images,_ in results])
if __name__ == "__main__":
    main()
