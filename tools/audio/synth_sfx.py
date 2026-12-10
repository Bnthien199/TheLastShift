"""Tổng hợp các hiệu ứng âm thanh còn thiếu cho THE LAST SHIFT (mono, 44,1 kHz, 16-bit).

Âm thanh do nhóm tự tạo bằng code, không dùng nguồn ngoài, nên không vướng bản quyền.
    python tools/audio/synth_sfx.py
Ghi đè các tệp .wav trong Assets/_TheLastShift/Audio/{Player,Watcher}; tệp .meta giữ nguyên GUID.
"""
from __future__ import annotations

import wave
from pathlib import Path

import numpy as np
from scipy.signal import butter, sosfilt

SR = 44100
ROOT = Path(__file__).resolve().parents[2] / "Assets/_TheLastShift/Audio"


def t(seconds: float) -> np.ndarray:
    return np.arange(int(SR * seconds)) / SR


def noise(seconds: float, rng: np.random.Generator) -> np.ndarray:
    return rng.standard_normal(int(SR * seconds))


def band(x: np.ndarray, low: float | None, high: float | None, order: int = 4) -> np.ndarray:
    if low and high:
        sos = butter(order, [low, high], btype="bandpass", fs=SR, output="sos")
    elif low:
        sos = butter(order, low, btype="highpass", fs=SR, output="sos")
    else:
        sos = butter(order, high, btype="lowpass", fs=SR, output="sos")
    return sosfilt(sos, x)


def env(n: int, attack: float, decay: float) -> np.ndarray:
    """Đường bao tấn công tuyến tính rồi tắt dần theo hàm mũ."""
    x = np.arange(n) / SR
    a = np.clip(x / max(attack, 1e-4), 0, 1)
    return a * np.exp(-np.maximum(x - attack, 0) / decay)


def fade(x: np.ndarray, ms: float = 5) -> np.ndarray:
    """Làm mềm 5 ms đầu và cuối để không có tiếng tách ở mép clip."""
    k = min(int(SR * ms / 1000), len(x) // 2)
    ramp = np.linspace(0, 1, k)
    x = x.copy()
    x[:k] *= ramp
    x[-k:] *= ramp[::-1]
    return x


def place(total: float, *parts: tuple[float, np.ndarray]) -> np.ndarray:
    out = np.zeros(int(SR * total))
    for offset, part in parts:
        i = int(SR * offset)
        n = min(len(part), len(out) - i)
        out[i:i + n] += part[:n]
    return out


def write(path: Path, x: np.ndarray, peak: float = 0.89) -> None:
    x = fade(x)
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())
    print(f"{path.relative_to(ROOT.parents[2])}  {len(x) / SR:.2f}s")


def watcher_step(seed: int) -> np.ndarray:
    """Bước chân nặng của quái: tiếng thịch trầm + bụi đất + tiếng cào ngắn."""
    rng = np.random.default_rng(seed)
    d = 0.42
    base = 48 + 10 * rng.random()
    tt = t(d)
    # Tần số trượt xuống nhẹ cho cảm giác khối lượng.
    thump = np.sin(2 * np.pi * (base * tt + 18 * (1 - np.exp(-tt * 30)) / 30)) * env(len(tt), 0.004, 0.11)
    body = band(noise(d, rng), 70, 420) * env(len(tt), 0.002, 0.06) * 0.9
    grit = band(noise(0.18, rng), 1200, 4200) * env(int(SR * 0.18), 0.03, 0.05) * 0.18
    return place(d, (0, thump * 1.4), (0, body), (0.05 + 0.03 * rng.random(), grit))


def flashlight_click(on: bool) -> np.ndarray:
    """Công tắc đèn pin: hai tiếng tách cơ khí; bật cao hơn, tắt trầm hơn."""
    rng = np.random.default_rng(7 if on else 8)
    d = 0.09
    f = 3100 if on else 2300

    def tick(freq: float, gain: float) -> np.ndarray:
        n = int(SR * 0.03)
        click = band(noise(0.03, rng), 1500, 9000) * env(n, 0.0005, 0.003)
        ring = np.sin(2 * np.pi * freq * t(0.03)) * env(n, 0.0005, 0.008) * 0.5
        return (click + ring) * gain

    return place(d, (0.0, tick(f, 1.0)), (0.028 if on else 0.02, tick(f * 0.82, 0.55)))


def item_pickup() -> np.ndarray:
    """Nhặt đồ: tiếng sột soạt ngắn + hai nốt chuông trầm, hợp không khí kinh dị."""
    rng = np.random.default_rng(11)
    d = 0.75
    rustle_n = int(SR * 0.16)
    rustle = band(noise(0.16, rng), 900, 6000) * np.sin(np.linspace(0, np.pi, rustle_n)) * 0.35

    def bell(freq: float, seconds: float) -> np.ndarray:
        tt = t(seconds)
        tone = (np.sin(2 * np.pi * freq * tt) + 0.35 * np.sin(2 * np.pi * freq * 2.01 * tt)
                + 0.12 * np.sin(2 * np.pi * freq * 3.98 * tt))
        return tone * env(len(tt), 0.006, 0.22)

    return place(d, (0, rustle), (0.06, bell(587.3, 0.6) * 0.5), (0.15, bell(880.0, 0.55) * 0.42))


def main() -> None:
    for i in range(4):
        write(ROOT / f"Watcher/WatcherHeavyStep0{i + 1}.wav", watcher_step(100 + i))
    write(ROOT / "Player/FlashlightOn.wav", flashlight_click(True), 0.7)
    write(ROOT / "Player/FlashlightOff.wav", flashlight_click(False), 0.7)
    write(ROOT / "Player/ItemPickup.wav", item_pickup(), 0.7)


if __name__ == "__main__":
    main()
