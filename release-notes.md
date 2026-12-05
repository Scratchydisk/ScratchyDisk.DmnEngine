# ScratchyDisk.DmnEngine 2.3.0

## DMN 1.6 B-FEEL

- Models that declare the DMN 1.6 B-FEEL URI are now evaluated instead of rejected.
- B-FEEL uses two-valued boolean logic: comparisons, `between`, `in`, `and`, `or` and `not` return `false` (or `true` for `!=`) where FEEL would return `null`.
- Failed operations return type-specific defaults: `false`, `0`, `""`, the epoch date/time, a zero duration, an empty collection or the empty range `(0..0)`.
- Numeric list functions (`sum`, `mean`, `median`, `product`, `stddev` and `mode`) ignore non-numeric items.
- Addition, subtraction, multiplication, division and exponentiation apply the B-FEEL coercion rules.
- Substituted defaults are recorded in `DmnExecutionContext.Diagnostics` as `B-FeelWarning` entries.
- A later B-FEEL URI is rejected in a 1.6 model with a clear version error rather than being evaluated with 1.6 semantics.

## Documentation

- New guides for boxed expressions, DMN editor coverage and the differences between FEEL and B-FEEL.
- The readme and support matrix now record B-FEEL 1.6 as supported.

## Compatibility

- `master` remains the stable DMN 1.1–1.6 line.
- DMN 1.7 Beta 1 support, including B-FEEL 1.7 and FEEL libraries, is experimental on the `preview/dmn17` branch.
- Runtime dependencies: Antlr4.Runtime.Standard 4.13.1 and NLog 6.2.2.
