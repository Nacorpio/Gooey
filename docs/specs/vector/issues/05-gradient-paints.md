# 05: Gradient paints on paths

Status: ready-for-agent
Type: task
Blocked by: 03

**What to build:** fills and strokes painted with gradients.

- [ ] Linear and radial gradients (including a focal point) paint fills and strokes, with pad, repeat and reflect spread.
- [ ] Gradient stops interpolate in OKLab by default, or the space a Token chooses, exactly as gradients on Elements do (ADR-0027, color ticket 04), so a path and a box with the same gradient look the same.
- [ ] Gradients do not band visibly on 8-bit output.
- [ ] Golden images cover each gradient kind and spread mode.
