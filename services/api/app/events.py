"""Sự kiện game gửi cho api và cách đổi chúng thành điểm dữ liệu Adafruit."""
from __future__ import annotations

import json
from datetime import datetime, timezone
from typing import Annotated, Literal, Optional, Union

from pydantic import BaseModel, ConfigDict, Field

from .config import LABELS
from .sender import Point

RunId = Annotated[str, Field(min_length=4, max_length=64, pattern=r"^[A-Za-z0-9_-]+$")]
Score = Optional[Annotated[float, Field(ge=0, le=100)]]

STAGES = ("NightShift", "PowerFailure", "Investigation", "Recovery", "Subject017", "Escape", "FinalReport")


class _Event(BaseModel):
    model_config = ConfigDict(extra="forbid")
    runId: RunId
    occurredAtUtc: Optional[datetime] = None

    def created_at(self) -> Optional[str]:
        if self.occurredAtUtc is None:
            return None
        moment = self.occurredAtUtc if self.occurredAtUtc.tzinfo else self.occurredAtUtc.replace(tzinfo=timezone.utc)
        # Adafruit từ chối created_at ở tương lai; đồng hồ máy lệch thì để server tự gán.
        if moment > datetime.now(timezone.utc):
            return None
        return moment.astimezone(timezone.utc).isoformat().replace("+00:00", "Z")


class StageCompleted(_Event):
    type: Literal["mission.stage_completed"]
    stage: Literal[STAGES]  # type: ignore[valid-type]
    elapsedSeconds: Annotated[float, Field(ge=0, le=86400)]


class RecognitionResult(_Event):
    type: Literal["recognition.result"]
    label: Literal[LABELS]  # type: ignore[valid-type]
    confidence: Annotated[float, Field(ge=0, le=1)]
    accepted: bool
    modelVersion: Annotated[str, Field(min_length=1, max_length=80)]


class CircuitCompleted(_Event):
    type: Literal["circuit.completed"]
    attempts: Annotated[int, Field(ge=1, le=999)]
    durationMs: Annotated[int, Field(ge=0, le=600000)]
    source: Literal["phone_ar", "pc_bench"]


class CompetencyReport(_Event):
    type: Literal["competency.report"]
    stem: Score = None
    logic: Score = None
    aiLiteracy: Score = None


class RunFinished(_Event):
    type: Literal["run.finished"]
    status: Literal["Completed", "GameOver", "Quit"]
    durationSeconds: Annotated[float, Field(ge=0, le=86400)]


GameEvent = Annotated[Union[StageCompleted, RecognitionResult, CircuitCompleted, CompetencyReport, RunFinished],
                      Field(discriminator="type")]


def _mission(event: _Event, **fields) -> Point:
    # Giá trị feed giới hạn 1 KB; JSON ngắn gọn để dashboard stream đọc được.
    text = json.dumps({"run": event.runId[:12], "event": event.type, **fields}, ensure_ascii=False, separators=(",", ":"))
    return Point("mission-events", text[:1000], event.created_at())


def to_points(event: GameEvent) -> list[Point]:
    when = event.created_at()
    if isinstance(event, StageCompleted):
        return [_mission(event, stage=event.stage, t=round(event.elapsedSeconds))]
    if isinstance(event, RecognitionResult):
        return [
            Point("recognition-label", event.label, when),
            Point("recognition-confidence", round(event.confidence * 100, 1), when),
        ]
    if isinstance(event, CircuitCompleted):
        return [_mission(event, attempts=event.attempts, seconds=round(event.durationMs / 1000, 1), source=event.source)]
    if isinstance(event, CompetencyReport):
        pairs = (("score-stem", event.stem), ("score-logic", event.logic), ("score-ai", event.aiLiteracy))
        return [Point(feed, round(value, 1), when) for feed, value in pairs if value is not None]
    if isinstance(event, RunFinished):
        return [_mission(event, status=event.status, minutes=round(event.durationSeconds / 60, 1))]
    raise TypeError(type(event).__name__)
