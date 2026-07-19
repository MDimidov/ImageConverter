# Batch rename

Phase 8 can plan output-only names before conversion using `{name}`, `{ext}`, `{sourceExt}`, `{index}`, `{date}`, `{width}`, `{height}`, `{preset}` and `{format}`. `{index:0001}` and .NET date formats such as `{date:yyyy-MM-dd}` are supported.

Planning sorts normalized source paths, applies start/increment, prefix/suffix, space and case rules, replaces invalid Windows characters, rejects reserved device names, traversal, absolute templates and overlong paths, then assigns conflict-safe suffixes. It never renames a source or RAW file. Replacement continues to target the verified original path; cross-format/batch-renamed replacement remains rejected by the existing safety evaluator.
