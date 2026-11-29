# Data model

| Element | Data |
| --- | --- |
| Internal match | Token length and ordered file-index/start-token locations |
| Line duplication | `eligibleLines`, `duplicatedLines`, nullable `percentage` |
| File result | Existing path and occurrence count plus line duplication |
| Selection result | Existing clone groups and file statistics plus an aggregate line duplication |

The same source path and physical line belong to a count at most once.
Percentage is computed as 100 times duplicated lines divided by eligible
lines. Counts use integer values and the percentage is unrounded in JSON.
