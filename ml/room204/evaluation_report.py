"""Turn evaluation.json from train_export.py / select_battery_refresh.py into a report.

Writes EVALUATION.md plus one confusion-matrix PNG per evaluated set. Every number comes
from evaluation.json; nothing is recomputed or estimated here.

    python ml/room204/evaluation_report.py --evaluation release/evaluation.json --output release/report
"""
import argparse
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

CLASSES = ("battery_aa", "battery_aaa", "cable", "key", "plastic_card", "flashlight", "other")


def find_sets(node, path=()):
    """Yield (name, stats) for every dict that carries a confusion matrix."""
    if isinstance(node, dict):
        if "confusionMatrix" in node and "perClass" in node:
            yield " / ".join(path) or "evaluation", node
        for key, value in node.items():
            if key not in ("confusionMatrix", "perClass"):
                yield from find_sets(value, path + (str(key),))
    elif isinstance(node, list):
        for i, value in enumerate(node):
            yield from find_sets(value, path + (str(i),))


def font(size):
    for name in ("arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def draw_matrix(matrix, labels, title, target):
    n, cell, left, top = len(labels), 64, 150, 90
    image = Image.new("RGB", (left + n * cell + 20, top + n * cell + 110), "white")
    d = ImageDraw.Draw(image)
    small, big = font(13), font(16)
    d.text((10, 10), title, fill="black", font=big)
    d.text((left, top - 46), "Dự đoán (cột)", fill="#444", font=small)
    d.text((10, top - 20), "Nhãn thật (hàng)", fill="#444", font=small)
    for i, row in enumerate(matrix):
        total = max(1, sum(row))
        for j, value in enumerate(row):
            share = value / total
            shade = int(255 - 190 * share)
            colour = (shade, shade, 255) if i == j else (255, shade, shade)
            x, y = left + j * cell, top + i * cell
            d.rectangle((x, y, x + cell, y + cell), fill=colour if value else "white", outline="#ccc")
            d.text((x + cell / 2, y + cell / 2), str(value), fill="black", font=big, anchor="mm")
    for k, name in enumerate(labels):
        d.text((left - 8, top + k * cell + cell / 2), name, fill="black", font=small, anchor="rm")
        label = Image.new("RGBA", (cell + 50, 20), (255, 255, 255, 0))
        ImageDraw.Draw(label).text((0, 2), name, fill="black", font=small)
        image.paste(label.rotate(35, expand=True), (left + k * cell, top + n * cell + 4), label.rotate(35, expand=True))
    image.save(target)


def pct(value):
    return "—" if value is None else f"{value * 100:.1f}%"


def section(name, stats, image_name):
    lines = [f"## {name}", ""]
    lines.append(f"- Số ảnh: **{stats.get('count')}** · Accuracy: **{pct(stats.get('accuracy'))}** · Macro F1: **{stats.get('macroF1', 0):.3f}**")
    if "batteries" in stats:
        lines.append(f"- Pin được nhận qua bước 204: {stats.get('batteriesAccepted')}/{stats.get('batteries')}"
                     f" (AA {stats.get('batteryAaAccepted')}, AAA {stats.get('batteryAaaAccepted')})")
        lines.append(f"- Vật không phải pin bị nhận nhầm: {stats.get('nonBatteriesAccepted')}/{stats.get('nonBatteries')}")
    wrong = stats.get("incorrectlyAcceptedIds") or []
    if wrong:
        lines.append(f"- ID ảnh bị nhận nhầm: {', '.join(map(str, wrong))}")
    lines += ["", f"![Confusion matrix]({image_name})", "",
              "| Lớp | Số ảnh | Đúng | Precision | Recall | F1 |", "| --- | ---: | ---: | ---: | ---: | ---: |"]
    for row in stats["perClass"]:
        lines.append(f"| {row['label']} | {row['count']} | {row['correct']} | {pct(row['precision'])} | {pct(row['recall'])} | {row['f1']:.3f} |")
    return lines + [""]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--evaluation", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--model-version", default=None)
    args = parser.parse_args()

    data = json.loads(args.evaluation.read_text(encoding="utf-8"))
    sets = list(find_sets(data))
    if not sets:
        raise SystemExit(f"{args.evaluation} không có khối nào chứa confusionMatrix và perClass.")
    args.output.mkdir(parents=True, exist_ok=True)
    version = args.model_version or (data.get("modelVersion") if isinstance(data, dict) else None) or "không ghi"
    lines = ["# Báo cáo đánh giá model phòng 204", "",
             f"Model: `{version}` · Nguồn số liệu: `{args.evaluation.name}` (tạo bởi train_export.py / select_battery_refresh.py).", ""]
    for index, (name, stats) in enumerate(sets):
        labels = [row["label"] for row in stats["perClass"]] or list(CLASSES)
        image_name = f"confusion_{index}.png"
        draw_matrix(stats["confusionMatrix"], labels, f"{version} · {name}", args.output / image_name)
        lines += section(name, stats, image_name)
    (args.output / "EVALUATION.md").write_text("\n".join(lines), encoding="utf-8")
    print(f"Đã ghi {len(sets)} bộ đánh giá vào {args.output / 'EVALUATION.md'}")


if __name__ == "__main__":
    main()
