# Batch rename

Phase 8 can plan output-only names before conversion using `{name}`, `{ext}`, `{sourceExt}`, `{index}`, `{date}`, `{width}`, `{height}`, `{preset}` and `{format}`. `{index:0001}` and .NET date formats such as `{date:yyyy-MM-dd}` are supported.

Planning sorts normalized source paths, applies start/increment, prefix/suffix, space and case rules, replaces invalid Windows characters, rejects reserved device names, traversal, absolute templates and overlong paths, then assigns conflict-safe suffixes. Batch rename changes only the intermediate converted-output name and never directly renames a source or RAW file. If replacement is separately enabled and confirmed, the safety evaluator still targets the verified original: same-extension output replaces that path atomically, while cross-format output is moved beside it under the original base name with a conflict-safe suffix before the old source is deleted.
