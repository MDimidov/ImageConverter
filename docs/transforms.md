# Rotation and cropping

The fixed pipeline order is: decode, normalize EXIF orientation, RAW development or SVG rasterization, user rotation/flip, crop, resize, watermark, encode, verify. Rotation supports 0/90/180/270 degrees and horizontal/vertical flip. Autorotation occurs once before user transforms.

Custom crop rectangles use normalized coordinates. Values must be finite, positive, inside `[0,1]`, and produce non-empty minimum dimensions; invalid rectangles are rejected rather than silently clamped. The model also defines original/free/1:1/4:3/3:2/16:9/9:16 choices for centered or preview selection workflows.

Frame export applies the identical transform to every composed frame. Static target-size trials reuse one transformed raster, so every trial has identical rotation and crop.
