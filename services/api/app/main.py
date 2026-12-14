"""THE LAST SHIFT cloud api: nhận sự kiện từ game, giữ API key Adafruit IO và đẩy dữ liệu lên feed."""
from __future__ import annotations

import hmac
import logging
from contextlib import asynccontextmanager
from typing import Optional

from fastapi import Depends, FastAPI, Header, HTTPException
from pydantic import TypeAdapter, ValidationError

from .config import FEEDS, GROUP_KEY, Settings
from .events import GameEvent, to_points
from .sender import AdafruitSender

logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(name)s: %(message)s")

_event_adapter = TypeAdapter(GameEvent)


def create_app(settings: Optional[Settings] = None, sender: Optional[AdafruitSender] = None) -> FastAPI:
    settings = settings or Settings()
    sender = sender or AdafruitSender(settings)

    @asynccontextmanager
    async def lifespan(_: FastAPI):
        await sender.start()
        try:
            yield
        finally:
            await sender.stop()

    app = FastAPI(title="THE LAST SHIFT cloud api", version="1.0.0", lifespan=lifespan)
    app.state.settings = settings
    app.state.sender = sender

    def check_token(x_game_token: Optional[str] = Header(default=None)) -> None:
        if settings.game_token and not hmac.compare_digest(x_game_token or "", settings.game_token):
            raise HTTPException(status_code=401, detail="invalid game token")

    @app.get("/health")
    def health() -> dict:
        return {"status": "ok", "dryRun": settings.dry_run}

    @app.get("/v1/status", dependencies=[Depends(check_token)])
    def status() -> dict:
        s = sender.stats
        return {
            "dryRun": settings.dry_run,
            "group": GROUP_KEY,
            "feeds": list(FEEDS),
            "queued": len(sender.queue),
            "accepted": s.accepted,
            "sent": s.sent,
            "failed": s.failed,
            "throttled": s.throttled,
            "droppedQueueFull": s.dropped_queue_full,
            "lastError": s.last_error,
            "recent": list(s.recent)[-10:],
        }

    @app.post("/v1/events", status_code=202, dependencies=[Depends(check_token)])
    def post_event(body: dict) -> dict:
        try:
            event = _event_adapter.validate_python(body)
        except ValidationError as error:
            raise HTTPException(status_code=422, detail=error.errors(include_url=False, include_context=False)) from None
        points = to_points(event)
        queued = sender.enqueue(points)
        return {"accepted": len(points), "queued": queued, "dryRun": settings.dry_run}

    return app


app = create_app()
