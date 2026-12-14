"""Hàng đợi gửi điểm dữ liệu lên Adafruit IO, tôn trọng giới hạn điểm/phút của gói miễn phí."""
from __future__ import annotations

import asyncio
import logging
import time
from collections import deque
from dataclasses import dataclass, field
from typing import Any, Deque, Optional

import httpx

from .config import Settings

log = logging.getLogger("tls.sender")


@dataclass
class Point:
    feed: str  # khóa feed trong group, ví dụ "score-stem"
    value: Any
    created_at: Optional[str] = None
    attempts: int = 0


@dataclass
class SenderStats:
    accepted: int = 0
    sent: int = 0
    dropped_queue_full: int = 0
    failed: int = 0
    throttled: int = 0
    last_error: Optional[str] = None
    recent: Deque[dict] = field(default_factory=lambda: deque(maxlen=50))


class AdafruitSender:
    MAX_ATTEMPTS = 3
    THROTTLE_BACKOFF_SECONDS = 60.0  # Adafruit khuyên chờ một phút khi bị 429

    def __init__(self, settings: Settings, client: Optional[httpx.AsyncClient] = None,
                 sleep=asyncio.sleep, clock=time.monotonic):
        self.settings = settings
        self.queue: Deque[Point] = deque()
        self.stats = SenderStats()
        self._client = client
        self._owns_client = client is None
        self._sleep = sleep
        self._clock = clock
        self._wake = asyncio.Event()
        self._task: Optional[asyncio.Task] = None
        self._next_slot = 0.0

    @property
    def interval(self) -> float:
        return 60.0 / max(self.settings.points_per_minute, 1.0)

    def enqueue(self, points: list[Point]) -> int:
        for point in points:
            if len(self.queue) >= self.settings.queue_limit:
                self.queue.popleft()  # bỏ điểm cũ nhất, giữ dữ liệu mới
                self.stats.dropped_queue_full += 1
            self.queue.append(point)
            self.stats.accepted += 1
        self._wake.set()
        return len(self.queue)

    async def start(self) -> None:
        if self._client is None:
            self._client = httpx.AsyncClient(timeout=10.0)
        self._task = asyncio.create_task(self._run(), name="adafruit-sender")

    async def stop(self) -> None:
        if self._task:
            self._task.cancel()
            try:
                await self._task
            except asyncio.CancelledError:
                pass
        if self._owns_client and self._client:
            await self._client.aclose()

    async def _run(self) -> None:
        while True:
            if not self.queue:
                self._wake.clear()
                await self._wake.wait()
                continue
            await self.drain_one()

    async def drain_one(self) -> None:
        """Gửi một điểm, chờ đúng khoảng cách để không vượt giới hạn. Tách riêng để test."""
        wait = self._next_slot - self._clock()
        if wait > 0:
            await self._sleep(wait)
        point = self.queue.popleft()
        self._next_slot = self._clock() + self.interval
        outcome = await self._send(point)
        if outcome == "retry":
            point.attempts += 1
            if point.attempts < self.MAX_ATTEMPTS:
                self.queue.appendleft(point)
            else:
                self.stats.failed += 1
        elif outcome == "throttled":
            self.queue.appendleft(point)
            self._next_slot = self._clock() + self.THROTTLE_BACKOFF_SECONDS

    async def _send(self, point: Point) -> str:
        record = {"feed": point.feed, "value": point.value, "dryRun": self.settings.dry_run}
        if self.settings.dry_run:
            log.info("[dry-run] %s = %s", self.settings.feed_key(point.feed), point.value)
            self.stats.sent += 1
            self.stats.recent.append(record)
            return "ok"
        url = (f"{self.settings.aio_base_url}/api/v2/{self.settings.aio_username}"
               f"/feeds/{self.settings.feed_key(point.feed)}/data")
        body = {"value": point.value}
        if point.created_at:
            body["created_at"] = point.created_at
        try:
            response = await self._client.post(url, json=body, headers={"X-AIO-Key": self.settings.aio_key})
        except httpx.HTTPError as error:
            self.stats.last_error = f"network: {type(error).__name__}"
            return "retry"
        if response.status_code in (200, 201):
            self.stats.sent += 1
            self.stats.recent.append(record)
            return "ok"
        if response.status_code == 429:
            self.stats.throttled += 1
            self.stats.last_error = "429 throttled"
            return "throttled"
        self.stats.last_error = f"HTTP {response.status_code}: {response.text[:200]}"
        if response.status_code >= 500:
            return "retry"
        # 4xx khác (sai key, feed chưa tạo, giá trị quá 1 KB): gửi lại cũng không khá hơn.
        self.stats.failed += 1
        log.warning("Bỏ điểm %s: %s", point.feed, self.stats.last_error)
        return "dropped"
