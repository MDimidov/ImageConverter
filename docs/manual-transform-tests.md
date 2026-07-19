# Manual transform tests

- Test 0/90/180/270, horizontal/vertical flip and EXIF-oriented sources for double rotation.
- Test normalized, centered and aspect crops including invalid/empty selections.
- Test JPEG, PNG alpha, GIF/WebP animation, RAW and SVG; confirm every frame is identical in geometry.
- Test target-size mode and cancellation; confirm no temporary files and unchanged sources.
