"""Tạo group, feeds và dashboard trên Adafruit IO. Chạy lại nhiều lần vẫn an toàn.

    docker compose run --rm api python -m app.setup_feeds
"""
from __future__ import annotations

import sys

import httpx

from .config import FEEDS, GROUP_KEY, Settings

DASHBOARD_KEY = "the-last-shift"

# (visual_type, feed, tiêu đề block, properties, size_x, size_y). Bố cục theo dashboard mẫu của nhóm:
# hàng 1 gauge độ tin cậy + biểu đồ theo thời gian; hàng 2 nhật ký + nhãn nhận diện; hàng 3 ba gauge năng lực.
BLOCKS = [
    ("gauge", "recognition-confidence", "Độ tin cậy AI (%)",
     {"minValue": "0", "maxValue": "100", "label": "%", "minWarning": "60"}, 4, 4),
    ("line_chart", "recognition-confidence", "Độ tin cậy nhận diện theo thời gian",
     {"xAxisLabel": "Thời gian", "yAxisLabel": "%", "yAxisMin": "0", "yAxisMax": "100", "historyHours": "24"}, 8, 4),
    ("stream", "mission-events", "Nhật ký nhiệm vụ & Nhận diện",
     {"fontSize": "12", "showTimestamp": "yes", "showName": "yes"}, 4, 4),
    ("text", "recognition-label", "Vật vừa nhận diện", {"fontSize": "24"}, 4, 2),
    ("gauge", "score-stem", "Năng lực STEM", {"minValue": "0", "maxValue": "100", "label": "STEM"}, 4, 4),
    ("gauge", "score-logic", "Năng lực Logic", {"minValue": "0", "maxValue": "100", "label": "Logic"}, 4, 4),
    ("gauge", "score-ai", "Năng lực AI Literacy", {"minValue": "0", "maxValue": "100", "label": "AI"}, 4, 4),
]
# Vị trí (x, y, w, h) trên lưới 16 cột của màn rộng (lg/xl), chép từ bố cục nhóm đã xếp tay trên Adafruit.
# Màn vừa và hẹp (md/sm/xs) xếp thành một cột.
LAYOUT = {
    "Độ tin cậy AI (%)": (0, 0, 4, 4),
    "Vật vừa nhận diện": (4, 2, 4, 2),
    "Năng lực STEM": (8, 0, 4, 4),
    "Năng lực AI Literacy": (12, 0, 4, 4),
    "Độ tin cậy nhận diện theo thời gian": (0, 4, 8, 4),
    "Nhật ký nhiệm vụ & Nhận diện": (8, 4, 4, 4),
    "Năng lực Logic": (12, 4, 4, 4),
}


def layouts(block_ids: dict[str, str]) -> dict:
    wide = [{"i": block_ids[t], "x": x, "y": y, "w": w, "h": h} for t, (x, y, w, h) in LAYOUT.items()]
    narrow, top = [], 0
    for t, (_, _, _, h) in LAYOUT.items():
        narrow.append({"i": block_ids[t], "x": 0, "y": top, "w": 4, "h": h})
        top += h
    return {"xl": wide, "lg": wide, "md": narrow, "sm": narrow, "xs": narrow}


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
                "name": "THE LAST SHIFT", "key": DASHBOARD_KEY, "show_header": False,
                "description": "Sự kiện nhiệm vụ, kết quả nhận diện DL và điểm năng lực của người chơi"}}), "tạo dashboard")
            block_ids = {}
            for visual, feed, title, properties, sx, sy in BLOCKS:
                block_ids[title] = str(ok(http.post(f"{base}/dashboards/{DASHBOARD_KEY}/blocks", json={"block": {
                    "visual_type": visual, "name": title, "properties": properties, "size_x": sx, "size_y": sy,
                    "block_feeds": [{"feed_id": f"{GROUP_KEY}.{feed}", "group_id": GROUP_KEY}]}}), f"tạo block {feed}")["id"])
            ok(http.post(f"{base}/dashboards/{DASHBOARD_KEY}/update_layouts",
                         json={"layouts": layouts(block_ids)}), "xếp bố cục")
            print(f"+ dashboard {DASHBOARD_KEY} ({len(BLOCKS)} block)")
    print(f"Xong. Dashboard: https://io.adafruit.com/{settings.aio_username}/dashboards/{DASHBOARD_KEY}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
