# Môi trường tái tạo huấn luyện, xuất ONNX và báo cáo đánh giá model phòng 204 (CPU).
# Dữ liệu và kết quả không nằm trong image: docker-compose gắn ./data và ./ml-output vào /data, /output.
FROM python:3.12-slim

ENV PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1 TF_CPP_MIN_LOG_LEVEL=2
# ffmpeg cho extract_video_frames.py
RUN apt-get update && apt-get install -y --no-install-recommends ffmpeg \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /srv/room204
COPY requirements.txt ./
RUN pip install --no-cache-dir -r requirements.txt

COPY *.py ./

RUN useradd --create-home --uid 10001 ml && mkdir -p /data /output && chown ml /data /output
USER ml

ENTRYPOINT ["python"]
CMD ["train_export.py", "--help"]
