---
name: windows-media-conversion-pipeline
description: "Use when: designing or reviewing local Windows media conversion pipelines for HEIC, HEIF, LIVP, MOV, MP4, FFmpeg, Magick.NET, file detection, output paths, and batch conversion reliability. Keywords: HEIC, HEIF, LIVP, MOV, MP4, Magick.NET, FFmpeg, image conversion, media pipeline."
---

# Windows Media Conversion Pipeline Skill

Use this skill to review local file conversion logic for correctness, safety, and extensibility.

## Checklist

- Format detection should not rely only on extension for destructive decisions.
- Conversion should preserve original files by default.
- Output path generation should avoid silent overwrites.
- HEIC/HEIF conversion should report codec/delegate failures clearly.
- LIVP extraction should handle missing image, missing video, corrupt archive, and unexpected entry names.
- Temporary files should be isolated per task and cleaned up safely.
- Batch conversion should continue after individual file failures.
- Progress should update before and after expensive operations.
- MOV to MP4 should be explicit about copy vs transcode behavior.
- External tool dependencies should be wrapped behind interfaces.

## Review Questions

- What happens when a supported extension contains invalid content?
- Can a partial LIVP extraction be reported as warning plus success?
- Are temp files cleaned when conversion fails or is canceled?
- Is the output naming deterministic and user-friendly?
- Can new formats be added without changing UI code?

## Recommended Outputs

- Conversion correctness issues.
- Error-handling improvements.
- Edge-case test suggestions.
- Dependency and licensing risks.