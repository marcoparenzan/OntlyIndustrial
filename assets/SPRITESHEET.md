# Dashboard spritesheet

`$(configFolder)\Hmi\conveyor-line\assets\images\ontly-industrial-sprites.png`
is a 1774 × 887 pixel RGBA PNG atlas. Lines are thin; depth and shadows use
hatching rather than solid black fills. The dashboard uses it with
`background-size: 400% 200%`.

| Row | Column 1 | Column 2 | Column 3 | Column 4 |
|---|---|---|---|---|
| 1 | Conveyor | Motor | Package | Truck |
| 2 | Technician | Analyst | Speech balloon | Inspector frame |

Assets contain no text. Labels, values, and relationships are dynamic HTML, so
they remain sharp during resizing and accessible to screen readers. The source
file remains at high resolution. The browser crops it through the `sprite-*`
classes in `Styles/tailwind.css`. The atlas path comes from the external HMI
package's `layout.yaml`.

Historical copies `ontly-industrial-sprites-v1.png` and `v2.png` remain beside
the current atlas for comparison. The HMI uses only the file referenced by the
layout's `asset` field. No spritesheet lives in `wwwroot`.

Characters in the second row remain available for slides or future narrative
scenes, but the current operational HMI does not render them.

`tools/remove-connected-background.mjs` removes only the background connected
to the edges when a generated atlas contains a simulated checkerboard. It
preserves enclosed white areas inside objects and produces a PNG with real alpha.
