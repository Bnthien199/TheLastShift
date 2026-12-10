import asyncio
import json

import httpx
import pytest
from fastapi.testclient import TestClient

from app.config import LABELS, Settings
from app.events import to_points
from app.main import _event_adapter, create_app
from app.sender import AdafruitSender, Point


def settings(**overrides) -> Settings:
    base = dict(aio_username="", aio_key="", aio_base_url="https://io.example", game_token="",
                points_per_minute=25, queue_limit=300)
    base.update(overrides)
    return Settings(**base)


def test_labels_match_unity_contract():
    from pathlib import Path
    rel = "Assets/_TheLastShift/Scripts/Progression/ScannerLabels.cs"
    # Dò ngược lên các thư mục cha; trong image Docker (/srv/tests) không có thư mục Assets.
    cs = next((d / rel for d in Path(__file__).resolve().parents if (d / rel).exists()), None)
    if cs is None:
        pytest.skip("ScannerLabels.cs không có trong image")
    text = cs.read_text(encoding="utf-8")
    for label in LABELS:
        assert f'"{label}"' in text


def test_dry_run_accepts_event_and_reports_status():
    app = create_app(settings())
    with TestClient(app) as client:
        assert client.get("/health").json() == {"status": "ok", "dryRun": True}
        r = client.post("/v1/events", json={"runId": "run_0001", "type": "competency.report",
                                            "stem": 75, "logic": 100, "aiLiteracy": None})
        assert r.status_code == 202
        assert r.json()["accepted"] == 2
        status = client.get("/v1/status").json()
        assert status["accepted"] == 2 and status["dryRun"] is True


@pytest.mark.parametrize("body", [
    {"runId": "run_0001", "type": "recognition.result", "label": "usb_cable", "confidence": .9, "accepted": True, "modelVersion": "m1"},
    {"runId": "run_0001", "type": "recognition.result", "label": "battery_aa", "confidence": 1.5, "accepted": True, "modelVersion": "m1"},
    {"runId": "bad id!", "type": "run.finished", "status": "Completed", "durationSeconds": 10},
    {"runId": "run_0001", "type": "unknown"},
    {"runId": "run_0001", "type": "competency.report", "stem": 101},
    {"runId": "run_0001", "type": "run.finished", "status": "Completed", "durationSeconds": 10, "extra": 1},
])
def test_invalid_events_are_rejected(body):
    with TestClient(create_app(settings())) as client:
        assert client.post("/v1/events", json=body).status_code == 422


def test_game_token_required_when_configured():
    with TestClient(create_app(settings(game_token="s3cret"))) as client:
        body = {"runId": "run_0001", "type": "run.finished", "status": "Completed", "durationSeconds": 600}
        assert client.post("/v1/events", json=body).status_code == 401
        assert client.post("/v1/events", json=body, headers={"X-Game-Token": "wrong"}).status_code == 401
        assert client.post("/v1/events", json=body, headers={"X-Game-Token": "s3cret"}).status_code == 202
        assert client.get("/health").status_code == 200


def test_event_mapping():
    rec = _event_adapter.validate_python({"runId": "run_0001", "type": "recognition.result", "label": "battery_aaa",
                                          "confidence": .873, "accepted": True, "modelVersion": "mnv2-1"})
    assert [(p.feed, p.value) for p in to_points(rec)] == [("recognition-label", "battery_aaa"), ("recognition-confidence", 87.3)]
    circuit = _event_adapter.validate_python({"runId": "run_0001abcdefghijk", "type": "circuit.completed",
                                              "attempts": 2, "durationMs": 41250, "source": "phone_ar"})
    [point] = to_points(circuit)
    assert point.feed == "mission-events"
    assert json.loads(point.value) == {"run": "run_0001abcd", "event": "circuit.completed",
                                       "attempts": 2, "seconds": 41.2, "source": "phone_ar"}
    future = _event_adapter.validate_python({"runId": "run_0001", "type": "run.finished", "status": "Completed",
                                             "durationSeconds": 60, "occurredAtUtc": "2999-01-01T00:00:00Z"})
    assert to_points(future)[0].created_at is None


class FakeClock:
    def __init__(self):
        self.now = 0.0
        self.slept = []

    def __call__(self):
        return self.now

    async def sleep(self, seconds):
        self.slept.append(seconds)
        self.now += seconds


def run(coro):
    return asyncio.new_event_loop().run_until_complete(coro)


def make_sender(responses, **overrides):
    calls = []

    def handler(request: httpx.Request):
        calls.append(request)
        status = responses.pop(0) if responses else 200
        return httpx.Response(status, json={"ok": status < 400})

    clock = FakeClock()
    client = httpx.AsyncClient(transport=httpx.MockTransport(handler))
    s = AdafruitSender(settings(aio_username="tls", aio_key="k", **overrides), client=client, sleep=clock.sleep, clock=clock)
    return s, calls, clock


def test_sender_posts_to_group_feed_with_key_and_spaces_requests():
    sender, calls, clock = make_sender([200, 200], points_per_minute=30)
    sender.enqueue([Point("score-stem", 80), Point("score-ai", 50, "2026-12-10T12:00:00Z")])
    run(sender.drain_one())
    run(sender.drain_one())
    assert calls[0].url == "https://io.example/api/v2/tls/feeds/thelastshift.score-stem/data"
    assert calls[0].headers["X-AIO-Key"] == "k"
    assert json.loads(calls[1].content) == {"value": 50, "created_at": "2026-12-10T12:00:00Z"}
    assert clock.slept == [pytest.approx(2.0)]  # 30 điểm/phút -> 2 giây giữa hai lần gửi
    assert sender.stats.sent == 2


def test_sender_backs_off_on_429_and_retries_5xx_then_gives_up():
    sender, calls, clock = make_sender([429, 200])
    sender.enqueue([Point("score-stem", 1)])
    run(sender.drain_one())
    assert sender.stats.throttled == 1 and len(sender.queue) == 1
    run(sender.drain_one())
    assert clock.slept[-1] == pytest.approx(60.0) and sender.stats.sent == 1

    sender, calls, _ = make_sender([503, 503, 503])
    sender.enqueue([Point("score-stem", 1)])
    for _ in range(3):
        run(sender.drain_one())
    assert len(calls) == 3 and sender.stats.failed == 1 and not sender.queue


def test_sender_drops_4xx_and_caps_queue():
    sender, calls, _ = make_sender([404], queue_limit=2)
    sender.enqueue([Point("a", 1), Point("b", 2), Point("c", 3)])
    assert [p.feed for p in sender.queue] == ["b", "c"] and sender.stats.dropped_queue_full == 1
    run(sender.drain_one())
    assert sender.stats.failed == 1 and "404" in sender.stats.last_error and len(sender.queue) == 1
