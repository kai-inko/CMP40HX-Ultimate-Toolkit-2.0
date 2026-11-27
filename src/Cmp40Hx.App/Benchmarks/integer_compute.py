"""Signed integer WMMA GEMM with int32 accumulation; compiled only on request."""

KERNEL = r"""
#include <mma.h>
using namespace nvcuda;
extern "C" __global__ void integer_gemm(const STORAGE* a, const STORAGE* bt, int* c, int n) {
    const int tile = blockIdx.x * (blockDim.x / 32) + threadIdx.x / 32;
    const int across = n / EDGE;
    if (tile >= across * across) return;
    const int row = tile / across * EDGE;
    const int col = tile % across * EDGE;
    wmma::fragment<wmma::matrix_a, EDGE, EDGE, STEP, INPUT, wmma::row_major> af;
    wmma::fragment<wmma::matrix_b, EDGE, EDGE, STEP, INPUT, wmma::col_major> bf;
    wmma::fragment<wmma::accumulator, EDGE, EDGE, STEP, int> sum;
    wmma::fill_fragment(sum, 0);
    for (int k = 0; k < n; k += STEP) {
        wmma::load_matrix_sync(af, a + 2 * (row * n + k) / PACK, 2 * n);
        wmma::load_matrix_sync(bf, bt + 2 * (col * n + k) / PACK, 2 * n);
        wmma::mma_sync(sum, af, bf, sum);
    }
    wmma::store_matrix_sync(c + row * n + col, sum, n, wmma::mem_row_major);
}
"""


def cuda_include():
    from pathlib import Path
    try:
        from cuda.pathfinder import find_nvidia_header_directory
        root = find_nvidia_header_directory("cudart")
    except ImportError:
        root = None
    if not root or not (Path(root) / "mma.h").is_file():
        # Preserve externally selected / legacy CuPy + system Toolkit environments.
        from cupy.cuda import get_cuda_path
        toolkit = get_cuda_path()
        root = str(Path(toolkit) / "include") if toolkit else None
        if not root or not (Path(root) / "mma.h").is_file():
            raise RuntimeError("CUDA header mma.h not found; reinstall benchmark prerequisites")
    if not (Path(root) / "crt" / "mma.h").is_file():
        raise RuntimeError(f"CUDA header crt/mma.h not found under {root}; reinstall benchmark prerequisites")
    return Path(root).as_posix()


def measure(cp, bits, *, check_only=False):
    import numpy as np

    n, iterations = (128 if check_only else 1024), 10
    edge, step, pack = (16, 16, 1) if bits == 8 else (8, 32, 8)
    storage = "signed char" if bits == 8 else "int"
    precision = storage if bits == 8 else "wmma::experimental::precision::s4"
    code = KERNEL.replace("STORAGE", storage).replace("INPUT", precision)
    code = code.replace("EDGE", str(edge)).replace("STEP", str(step)).replace("PACK", str(pack))
    include = cuda_include()
    kernel = cp.RawKernel(code, "integer_gemm", options=("-I" + include,), backend="nvrtc")

    rng = np.random.default_rng(40)
    limit = 1 << (bits - 1)
    a, bt = rng.integers(-limit, limit, (2, n, n), dtype=np.int8)

    def upload(matrix):
        if bits == 4:
            lanes = (matrix.reshape(n, -1, 8).astype(np.uint32) & 15)
            matrix = np.bitwise_or.reduce(lanes << np.arange(0, 32, 4, dtype=np.uint32), axis=-1)
        # Each logical K chunk occupies 16 bytes; pad to 32 for aligned WMMA loads.
        chunks = matrix.reshape(n, -1, step // pack)
        padded = np.zeros((n, n // step, 2 * step // pack), dtype=matrix.dtype)
        padded[:, :, :step // pack] = chunks
        return cp.asarray(padded)

    out = cp.empty((n, n), dtype=cp.int32)
    args = upload(a), upload(bt), out, np.int32(n)
    grid = ((n // edge) ** 2 // 4,)
    for _ in range(1 if check_only else 3):
        kernel(grid, (128,), args)
    if check_only:
        expected = a.astype(np.int32) @ bt.astype(np.int32).T
        if not np.array_equal(cp.asnumpy(out), expected):
            raise RuntimeError("GEMM result did not match the CPU reference")
        return None
    for section in (slice(0, edge), slice(n - edge, n)):
        expected = a[section].astype(np.int32) @ bt[section].astype(np.int32).T
        if not np.array_equal(cp.asnumpy(out[section, section]), expected):
            raise RuntimeError("GEMM result did not match the CPU reference tiles")
    start, end = cp.cuda.Event(), cp.cuda.Event()
    start.record()
    for _ in range(iterations):
        kernel(grid, (128,), args)
    end.record()
    end.synchronize()
    return 2 * n**3 * iterations / (cp.cuda.get_elapsed_time(start, end) * 1e9)
