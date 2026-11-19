"""Build editable lecture caption timing from the existing local recording transcript.

Sentence boundaries within ASR segments are estimated and can be refined in Unity.
Recording 10 is split at 18 seconds, before its closing announcement.
"""
import json
import re
import textwrap
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Tools/PrototypeAudio"
timeline = json.loads((SOURCE / "teacher-lecture-timeline.json").read_text())
transcripts = {part["number"]: part["segments"] for part in json.loads((SOURCE / "teacher-transcription.json").read_text())}
lines = []
for recording in timeline["segments"]:
    pending = ""
    sentence_start = None
    sentence_end = recording["start"]
    for segment in transcripts[recording["number"]]:
        if segment["start"] >= recording["duration"]:
            break
        text = segment["text"].strip()
        if recording["number"] == 10 and segment["end"] > recording["duration"]:
            text = text.split("I hope")[0].strip()
        pieces = re.findall(r"[^.!?]+[.!?]?", text)
        total = sum(len(piece) for piece in pieces) or 1
        used = 0
        segment_end = min(recording["duration"], segment["end"])
        for piece in pieces:
            start = recording["start"] + segment["start"] + (segment_end - segment["start"]) * used / total
            used += len(piece)
            end = recording["start"] + segment["start"] + (segment_end - segment["start"]) * used / total
            if sentence_start is None:
                sentence_start = start
            pending = (pending + " " + piece.strip()).strip()
            sentence_end = end
            if piece[-1:] in ".!?":
                lines.append(dict(speaker="Teacher", text=pending, startSeconds=round(sentence_start, 3), endSeconds=round(end, 3)))
                pending = ""
                sentence_start = None
    if pending:
        lines.append(dict(speaker="Teacher", text=pending, startSeconds=round(sentence_start, 3), endSeconds=round(sentence_end, 3)))
# Long spoken sentences remain readable as successive clauses, with every word retained.
MAX_CAPTION_CHARACTERS = 100
MIN_CAPTION_SECONDS = 1.2
MIN_TRAILING_CHARACTERS = 35


def split_caption(text, duration):
    chunks = textwrap.wrap(text, width=MAX_CAPTION_CHARACTERS,
                           break_long_words=False, break_on_hyphens=False)
    if len(chunks) < 2:
        return chunks
    tail_seconds = duration * len(chunks[-1]) / sum(map(len, chunks))
    if len(chunks[-1]) >= MIN_TRAILING_CHARACTERS and tail_seconds >= MIN_CAPTION_SECONDS:
        return chunks

    # Balance the last pair so a sentence does not end with a flashing one-word caption.
    words = (chunks[-2] + " " + chunks[-1]).split()
    boundaries = []
    for index in range(1, len(words)):
        left = " ".join(words[:index])
        right = " ".join(words[index:])
        if max(len(left), len(right)) <= MAX_CAPTION_CHARACTERS:
            boundaries.append((abs(len(left) - len(right)), left, right))
    if boundaries:
        _, chunks[-2], chunks[-1] = min(boundaries)
    return chunks


captions = []
for line in lines:
    chunks = split_caption(line["text"], line["endSeconds"] - line["startSeconds"])
    length = sum(len(chunk) for chunk in chunks)
    elapsed = 0
    for chunk in chunks:
        start = line["startSeconds"] + (line["endSeconds"] - line["startSeconds"]) * elapsed / length
        elapsed += len(chunk)
        end = line["startSeconds"] + (line["endSeconds"] - line["startSeconds"]) * elapsed / length
        captions.append(dict(speaker=line["speaker"], text=chunk, startSeconds=round(start, 3), endSeconds=round(end, 3)))
(SOURCE / "teacher-lecture-subtitles.json").write_text(json.dumps({"lines": captions}, indent=2), encoding="utf-8")
print("Prepared", len(captions), "lecture captions.")
