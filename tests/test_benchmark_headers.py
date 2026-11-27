"""CPU-only header discovery regression checks; no CUDA imports or GPU calls."""
import runpy
import sys
import tempfile
import types
import unittest
from pathlib import Path
from unittest.mock import Mock, patch


SCRIPT = Path(__file__).resolve().parents[1] / "src/Cmp40Hx.App/Benchmarks/integer_compute.py"
cuda_include = runpy.run_path(str(SCRIPT))["cuda_include"]


class HeaderDiscoveryTests(unittest.TestCase):
    def write_headers(self, root):
        (root / "crt").mkdir()
        (root / "mma.h").touch()
        (root / "crt" / "mma.h").touch()

    def discover(self, root, toolkit=None, legacy=False):
        finder = Mock(return_value=root)
        cuda = types.ModuleType("cuda")
        pathfinder = types.ModuleType("cuda.pathfinder")
        pathfinder.find_nvidia_header_directory = finder
        cupy = types.ModuleType("cupy")
        cupy_cuda = types.ModuleType("cupy.cuda")
        cupy_cuda.get_cuda_path = Mock(return_value=toolkit)
        with patch.dict(sys.modules, {"cuda": cuda, "cuda.pathfinder": None if legacy else pathfinder,
                                     "cupy": cupy, "cupy.cuda": cupy_cuda}):
            result = cuda_include()
        if not legacy:
            finder.assert_called_once_with("cudart")
        return result

    def test_wheel_header_directory_with_spaces(self):
        with tempfile.TemporaryDirectory(prefix="cuda headers ") as root:
            self.write_headers(Path(root))
            self.assertEqual(Path(root).as_posix(), self.discover(root))

    def test_wrapper_without_crt_header(self):
        with tempfile.TemporaryDirectory() as root:
            (Path(root) / "mma.h").touch()
            with self.assertRaisesRegex(RuntimeError, r"crt/mma\.h"):
                self.discover(root)

    def test_missing_header(self):
        with tempfile.TemporaryDirectory() as root:
            with self.assertRaisesRegex(RuntimeError, "mma.h not found"):
                self.discover(root)

    def test_missing_toolkit(self):
        with self.assertRaisesRegex(RuntimeError, "mma.h not found"):
            self.discover(None)

    def test_legacy_system_toolkit_without_pathfinder(self):
        with tempfile.TemporaryDirectory() as root:
            include = Path(root) / "include"
            include.mkdir()
            self.write_headers(include)
            self.assertEqual(include.as_posix(), self.discover(None, root, legacy=True))

    def test_system_toolkit_when_wheel_headers_missing(self):
        with tempfile.TemporaryDirectory() as root:
            include = Path(root) / "include"
            include.mkdir()
            self.write_headers(include)
            self.assertEqual(include.as_posix(), self.discover(None, root))


if __name__ == "__main__":
    unittest.main()
