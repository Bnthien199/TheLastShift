"""Cấu hình đọc từ biến môi trường (docker-compose truyền vào từ tệp .env)."""
from __future__ import annotations

import os
from dataclasses import dataclass, field

# Bộ nhãn phải trùng Assets/_TheLastShift/Scripts/Progression/ScannerLabels.cs và docs/INTEGRATION_CONTRACT.md.
LABELS = ("battery_aa", "battery_aaa", "cable", "key", "plastic_card", "flashlight", "other")

GROUP_KEY = "thelastshift"

# Khóa feed (trong group) -> (tên hiển thị, mô tả). Gói miễn phí cho tối đa 10 feed.
FEEDS: dict[str, tuple[str, str]] = {
    "mission-events": ("Mission events", "Sự kiện nhiệm vụ: qua màn, giải mạch AR, kết thúc lượt chơi"),
    "recognition-label": ("Recognition label", "Nhãn model DL dự đoán trên điện thoại"),
    "recognition-confidence": ("Recognition confidence", "Độ tin cậy (0-100%) của dự đoán"),
    "score-stem": ("Score STEM", "Điểm năng lực STEM cuối game (0-100)"),
    "score-logic": ("Score Logic", "Điểm năng lực Logic cuối game (0-100)"),
    "score-ai": ("Score AI Literacy", "Điểm năng lực AI Literacy cuối game (0-100)"),
}


def _float(name: str, default: float) -> float:
    try:
        return float(os.environ.get(name, default))
    except ValueError:
        return default


@dataclass(frozen=True)
class Settings:
    aio_username: str = field(default_factory=lambda: os.environ.get("AIO_USERNAME", "").strip())
    aio_key: str = field(default_factory=lambda: os.environ.get("AIO_KEY", "").strip())
    aio_base_url: str = field(default_factory=lambda: os.environ.get("AIO_BASE_URL", "https://io.adafruit.com").rstrip("/"))
    # Token chung giữa game và api. Bỏ trống thì không kiểm tra (chỉ nên dùng khi api chỉ nghe 127.0.0.1).
    game_token: str = field(default_factory=lambda: os.environ.get("GAME_TOKEN", "").strip())
    # Gói miễn phí: 30 điểm dữ liệu/phút. Mặc định chừa biên an toàn.
    points_per_minute: float = field(default_factory=lambda: _float("AIO_POINTS_PER_MINUTE", 25))
    queue_limit: int = field(default_factory=lambda: int(_float("QUEUE_LIMIT", 300)))

    @property
    def dry_run(self) -> bool:
        """Chưa có key thì chỉ ghi log, không gọi Adafruit. Tiện cho demo offline và test."""
        return not (self.aio_username and self.aio_key)

    def feed_key(self, feed: str) -> str:
        return f"{GROUP_KEY}.{feed}"
