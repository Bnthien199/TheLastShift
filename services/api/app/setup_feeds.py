"""Tạo group, feeds và dashboard trên Adafruit IO. Chạy lại nhiều lần vẫn an toàn.

    docker compose run --rm api python -m app.setup_feeds
"""
from __future__ import annotations

import sys

import httpx

from .config import FEEDS, GROUP_KEY, Settings

DASHBOARD_KEY = "the-last-shift"

# (visual_type, feed, properties, size_x, size_y)
BLOCKS = [
    ("stream", "mission-events", {"fontSize": "12", "showTimestamp": "yes", "showName": "no"}, 8, 5),
    ("gauge", "recognition-confidence", {"minValue": "0", "maxValue": "100", "label": "Độ tin cậy %", "minWarning": "60"}, 4, 5),
    ("line_chart", "recognition-confidence", {"xAxisLabel": "Thời gian", "yAxisLabel": "%", "yAxisMin": "0", "yAxisMax": "100", "historyHours": "72"}, 8, 4),
    ("text", "recognition-label", {"fontSize": "24"}, 4, 2),
    ("gauge", "score-stem", {"minValue": "0", "maxValue": "100", "label": "STEM"}, 4, 4),
    ("gauge", "score-logic", {"minValue": "0", "maxValue": "100", "label": "Logic"}, 4, 4),
    ("gauge", "score-ai", {"minValue": "0", "maxValue": "100", "label": "AI Literacy"}, 4, 4),
]


def main() -> int:
    settings = Settings()
    if settings.dry_run:
        print("Thiếu AIO_USERNAME hoặc AIO_KEY trong .env.", file=sys.stderr)
        return 2
    base = f"{settings.aio_base_url}/api/v2/{settings.aio_username}"
    with httpx.Client(headers={"X-AIO-Key": settings.aio_key}, timeout=15.0) as http:
        def ok(response: httpx.Response, what: str) -> dict:
            if response.status_code >= 400:
                raise SystemExit(f"{what}: HTTP {response.status_code} {response.text[:300]}")
            return response.json()

        if http.get(f"{base}/groups/{GROUP_KEY}").status_code == 404:
            ok(http.post(f"{base}/groups", json={"group": {"name": "The Last Shift", "key": GROUP_KEY}}), "tạo group")
            print(f"+ group {GROUP_KEY}")
        existing = {f["key"] for f in ok(http.get(f"{base}/groups/{GROUP_KEY}"), "đọc group").get("feeds", [])}
        for key, (name, description) in FEEDS.items():
            if f"{GROUP_KEY}.{key}" in existing or key in existing:
                continue
            ok(http.post(f"{base}/groups/{GROUP_KEY}/feeds",
                         json={"feed": {"name": name, "key": key, "description": description}}), f"tạo feed {key}")
            print(f"+ feed {GROUP_KEY}.{key}")

        if http.get(f"{base}/dashboards/{DASHBOARD_KEY}").status_code == 404:
            ok(http.post(f"{base}/dashboards", json={"dashboard": {
                "name": "THE LAST SHIFT", "key": DASHBOARD_KEY, "show_header": True,
                "description": "Sự kiện nhiệm vụ, kết quả nhận diện DL và điểm năng lực của người chơi"}}), "tạo dashboard")
            for visual, feed, properties, sx, sy in BLOCKS:
                ok(http.post(f"{base}/dashboards/{DASHBOARD_KEY}/blocks", json={"block": {
                    "visual_type": visual, "name": FEEDS[feed][0], "properties": properties, "size_x": sx, "size_y": sy,
                    "block_feeds": [{"feed_id": f"{GROUP_KEY}.{feed}", "group_id": GROUP_KEY}]}}), f"tạo block {feed}")
            print(f"+ dashboard {DASHBOARD_KEY} ({len(BLOCKS)} block)")
    print(f"Xong. Dashboard: https://io.adafruit.com/{settings.aio_username}/dashboards/{DASHBOARD_KEY}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
