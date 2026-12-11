# Tileable water ripple normal maps, made from filtered noise (no source art). Writes over the two textures in
# Assets/_/Art/Materials/WaterNormals so Water.mat and Pool.mat keep their references.
import numpy as np
from PIL import Image

N = 512
DST = "Assets/_/Art/Materials/WaterNormals/"


def height(seed, angle, stretch, falloff, cut):
    rng = np.random.default_rng(seed)
    f = np.fft.fftfreq(N) * N
    fx, fy = np.meshgrid(f, f)
    c, s = np.cos(angle), np.sin(angle)
    u, v = c * fx + s * fy, -s * fx + c * fy
    r = np.sqrt((u / stretch) ** 2 + (v * stretch) ** 2) + 1e-6
    amp = r ** -falloff * np.exp(-((r / cut) ** 2))
    amp[0, 0] = 0
    spec = amp * (rng.normal(size=(N, N)) + 1j * rng.normal(size=(N, N)))
    h = np.real(np.fft.ifft2(spec))
    return h / h.std()


def save(h, strength, name):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.dstack([-dx, dy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n * 0.5 + 0.5) * 255).round().astype(np.uint8)).save(DST + name, quality=95)


# Choppy diagonal ripples, like the old 0339.
choppy = height(339, 1.07, 3.0, 1.6, 90) + 0.35 * height(1339, 1.17, 1.5, 1.2, 160)
save(np.sign(choppy) * np.abs(choppy) ** 1.3, 1.4, "Water 0339normal.jpg")
# Long gentle horizontal swells with fine grain, like the old 0342.
swell = height(342, 1.5708, 3.0, 1.8, 50) + 0.03 * height(1342, 0.0, 1.0, 0.5, 250)
save(swell, 1.5, "water 0342normal.jpg")
