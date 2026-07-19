# Conversion history

History uses SQLite `history.db` in the active data directory. It is enabled by default, retains at most 1,000 newest records and 90 days, and stores file names rather than full paths unless the privacy setting explicitly enables paths. It never stores image data, thumbnails, GPS or metadata blobs.

Records include job/time, formats, sizes, reduction, preset, optimization/final quality, dimensions, status, warnings/failure code, duration, replacement and backup flags. Queries are newest-first and support status, format, text and date filters. History can be cleared, selected records can be removed through the service, and filtered data can be exported as UTF-8 CSV. Database failures are logged and never change conversion success.
