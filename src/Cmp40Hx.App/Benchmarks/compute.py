"""CUDA GEMM throughput workloads: FP32, odd FP16, and aligned FP16."""
import runpy
import sys
from pathlib import Path
from time import perf_counter

import torch


BENCHMARK_PROTOCOL = 2


def measure(size, dtype, device, iterations):
    a = torch.rand((size, size), dtype=dtype, device=device)
    b = torch.rand_like(a)
    for _ in range(5):
        _ = a @ b
    torch.cuda.synchronize(device)
    start = perf_counter()
    for _ in range(iterations):
        _ = a @ b
    torch.cuda.synchronize(device)
    seconds = perf_counter() - start
    return 2 * size**3 * iterations / (seconds * 1e12)


def run_integer(index, check_only):
    try:
        if torch.cuda.get_device_capability(index) != (7, 5):
            raise RuntimeError("this workload targets SM 7.5")
        import cupy as cp
        integer_measure = runpy.run_path(str(Path(__file__).with_name("integer_compute.py")))["measure"]
        device = cp.cuda.Device(index)
        if device.compute_capability != "75":
            raise RuntimeError("CuPy does not see SM 7.5 at this CUDA ordinal")
        with device:
            failed = False
            for bits in (8, 4):
                try:
                    speed = integer_measure(cp, bits, check_only=check_only)
                    if check_only:
                        print(f"[OK] INT{bits}: kernel compiled and result matched CPU", flush=True)
                    else:
                        print(f"INT{bits} WMMA        1024 x 1024    {speed:8.2f} TOPS", flush=True)
                except Exception as error:
                    failed = True
                    print(f"[--] INT{bits} unavailable: {error}", flush=True)
            return failed
    except Exception as error:
        for bits in (8, 4):
            print(f"[--] INT{bits} unavailable: {error}", flush=True)
        return True


def main():
    if sys.argv[1:] not in ([], ["--check-integer"]):
        print("Usage: compute.py [--check-integer]")
        return 2
    check_only = sys.argv[1:] == ["--check-integer"]
    if not torch.cuda.is_available():
        print("CUDA is unavailable in the selected PyTorch environment.")
        return 1
    targets = [
        i for i in range(torch.cuda.device_count())
        if "CMP 40HX" in torch.cuda.get_device_name(i).upper()
    ]
    if not targets:
        print("No CUDA device reports a CMP 40HX name; no other GPU was tested.")
        return 1
    torch.backends.cuda.matmul.allow_tf32 = False
    print(f"PyTorch {torch.__version__} | CUDA {torch.version.cuda}", flush=True)
    failed = False
    for index in targets:
        print(f"\nCUDA {index}: {torch.cuda.get_device_name(index)}", flush=True)
        if check_only:
            failed = run_integer(index, True) or failed
            continue
        with torch.cuda.device(index):
            # Workload protocol: quangduyitx/cmp40hx-unlocker/test_compute_tflops.py.
            for label, size, dtype, iterations in (
                ("FP32", 4096, torch.float32, 20),
                ("FP16 (odd)", 4095, torch.float16, 25),
                ("FP16 (aligned)", 8192, torch.float16, 25),
            ):
                try:
                    speed = measure(size, dtype, torch.device("cuda", index), iterations)
                    print(f"{label:16} {size:5} x {size:<5}  {speed:8.2f} TFLOPS", flush=True)
                except RuntimeError as error:
                    failed = True
                    print(f"{label}: {error}", flush=True)
        failed = run_integer(index, False) or failed
    if check_only:
        return int(failed)
    print("\nFP16 shapes do not prove which CUDA or Tensor Core kernel ran.")
    print("Integer results are for this WMMA microbenchmark, not peak hardware ratings.")
    return int(failed)


if __name__ == "__main__":
    sys.exit(main())
