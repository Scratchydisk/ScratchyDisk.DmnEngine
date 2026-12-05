# FEEL and B-FEEL

DMN has one expression grammar, FEEL, and two semantic profiles for it. B-FEEL (Business Friendly Enough Expression Language) is the second one, defined in chapter 11 of the specification. It is not a different syntax and not a different language to parse. It is FEEL with the error cases redefined.

This page summarises what changes, how the two dialects are selected, what DMN 1.7 Beta 1 added, and what the engine does with a B-FEEL declaration.

> **Status:** DMN 1.6 B-FEEL and the DMN 1.7 Beta 1 B-FEEL dialect are implemented on the preview branch. DMN 1.7 support is experimental and may change when the specification is finalised. 1.7 adds the §11.7 null-collection rules; the separate 1.7 FEEL library feature is covered in [FEEL libraries](feel-libraries.md).

## The one-sentence difference

In FEEL, `null` means either missing data or an execution error. In B-FEEL, `null` means missing data only; an operation that would fail returns a type-appropriate default and a warning is produced instead.

DMN 1.6 §11.1 and DMN 1.7 Beta 1 §11.1 both put it this way:

> In FEEL, the null value is used to both represent missing data or an execution error. In B-FEEL, null is used only to represent missing data. All operations and built-in functions that returns null in FEEL when an error occurs have their semantics modified in B-FEEL to return a non-null value. A warning message should still be produced when an error occurs.

The warning is a SHOULD, not a MUST. Returning the default is the normative part.

B-FEEL shares the FEEL grammar. A parser that already handles FEEL does not need a second grammar; it needs a second set of evaluation rules. Anything chapter 11 does not mention behaves exactly as FEEL.

## Is B-FEEL required?

No DMN conformance level requires it. Level 3 requires clause 10, the FEEL language. B-FEEL is chapter 11 and sits outside that requirement, so it is an optional dialect. An implementation can be fully Level 3 conformant without evaluating B-FEEL.

This matters for how an engine should handle the declaration. Treating B-FEEL as FEEL is not a harmless fallback: it silently changes results. The engine therefore evaluates the DMN 1.6 dialect and rejects later B-FEEL URIs that it does not yet implement.

## Selecting the dialect

The dialect is selected by the `expressionLanguage` attribute, on `definitions` or on an individual expression. A definitions-level value is the default for expressions that do not declare their own; an expression-level value wins.

```xml
<definitions xmlns="https://www.omg.org/spec/DMN/20240513/MODEL/"
             expressionLanguage="https://www.omg.org/spec/DMN/20240513/B-FEEL/">
  <decision id="d1" name="Decision">
    <variable id="d1_var" name="Decision" typeRef="number"/>
    <literalExpression id="d1_expr">
      <text>1 + null</text>
    </literalExpression>
  </decision>
</definitions>
```

The URI changed between versions:

| Version | URI to declare |
|---|---|
| DMN 1.6 | `https://www.omg.org/spec/DMN/20240513/B-FEEL/` |
| DMN 1.7 Beta 1 | `https://www.omg.org/spec/DMN/B-FEEL/` |
| Other languages (for example BPMN) using 1.7 Beta 1 | `https://www.omg.org/spec/DMN/B-FEEL/1.7` |

DMN 1.7 Beta 1 moved to the unversioned URI and added the rule that a version number must be appended when FEEL or B-FEEL is used outside DMN. A DMN model therefore uses the unversioned form; the versioned form is for embedding languages.

## Boolean: two-valued instead of three-valued

FEEL has three-valued logic: true, false and null. B-FEEL has two-valued logic. Boolean operators always return true or false, even when the operands have incompatible types.

An incompatible type makes the result `false`, except for `!=`, which makes it `true`.

| Expression | FEEL | B-FEEL |
|---|---|---|
| `"a" = 1` | null | false |
| `"a" < 1` | null | false |
| `"a" <= null` | null | false |
| `"a" > 1` | null | false |
| `null >= 1` | null | false |
| `not("a")` | null | false |
| `true and "x"` | null | false |
| `false or "x"` | null | false |
| `"a" in [1..100]` | null | false |
| `null between 1 and 100` | null | false |
| `"a" != 1` | null | true |

Built-in functions that return a boolean also return `false` where FEEL would return `null`:

| Expression | FEEL | B-FEEL |
|---|---|---|
| `matches("bad pattern", "[0-9")` | null | false |
| `before(date("2021-01-01"), null)` | null | false |
| `all(true, "x", true)` | null | false |
| `any(null)` | null | false |

This is the change most likely to affect expressions that feed a decision table or a condition. FEEL can produce null from a comparison; B-FEEL guarantees a boolean, so downstream `if`, `and`, `or` and output expressions see a definite value.

## Defaults by result type

Every failing operation returns a default for the type it was supposed to produce.

| Result type | B-FEEL default | Example |
|---|---|---|
| boolean | `false` | `not("a")` → `false` |
| number | `0` | `decimal("a", 0)` → `0` |
| string | `""` | `lowercase(12)` → `""` |
| date and time | `1970-01-01T00:00:00+00:00` | `date and time("a")` → epoch |
| date | `1970-01-01` | `date(null)` → epoch date |
| time | `00:00:00+00:00` | `time("a")` → midnight UTC |
| years and months duration | `P0M` | `duration("a")` → `P0M` |
| days and time duration | `P0S` | `days and time duration("a")` → `P0S` |
| collection | `[]` | `split("abc", 22)` → `[]` |
| range | `(0..0)` | `range("x")` → empty range |

The list functions that return a number (`mean`, `median`, `product`, `stddev`, `sum`) also ignore non-numeric items in their input list. `count` is unchanged and still counts nulls and non-numeric items.

| Expression | FEEL | B-FEEL |
|---|---|---|
| `sum([1, null, 3])` | null | 4 |
| `sum([1, "1", 3])` | null | 4 |
| `sum([])` | null | 0 |
| `mean(["a"])` | null | 0 |
| `mean([1, "a", 3])` | null | 2 |
| `count([1, null, 3])` | 3 | 3 |
| `mode([null, null, null, 1, 1, 2])` | null | `[1]` |

## Arithmetic

Addition and subtraction convert an incompatible operand instead of returning null:

| If either operand is | Conversion for `+` and `-` |
|---|---|
| string | convert the other operand with `string()`; subtraction returns `""` |
| number | convert the other operand with `number()` |
| date and time | convert the other operand with `duration()` |
| date | convert the other operand with `duration()` |
| time | convert the other operand with `duration()` |
| years and months duration | convert the other operand with `duration()` |
| days and time duration | convert the other operand with `duration()` |

Multiplication and division convert the other operand with `number()` when either side is a number or a duration. Exponentiation converts both operands with `number()`.

| Expression | FEEL | B-FEEL |
|---|---|---|
| `"The result is: " + 1` | null | `"The result is: 1"` |
| `5 + " minutes"` | null | `"5 minutes"` |
| `"This is " + null` | null | `"This is "` |
| `1 + null` | null | 1 |
| `null - 6` | null | -6 |
| `"abc" - 2` | null | `""` |
| `22 * "a"` | null | 0 |
| `null / 22` | null | 0 |
| `duration("P1Y") * null` | null | `P0M` |

## Collections and iteration

DMN 1.6 chapter 11 covered built-in functions that return collections (`split`, `mode`) but did not give grammar-level rules for null iteration contexts. DMN 1.7 Beta 1 expanded §11.7 with rules for the grammar constructs that can reference a null collection:

- `for` over a null iteration context returns `[]`;
- `some` and `every` over a null iteration context return `false`;
- `in` with a null positive unary test returns `false`.

| Expression | FEEL | B-FEEL |
|---|---|---|
| `for x in null return x` | null | `[]` |
| `some x in null satisfies x > 0` | null | false |
| `every x in null satisfies x > 0` | null | false |
| `1 in null` | null | false |
| `some x in [] satisfies x > 0` | false | false |
| `every x in [] satisfies x > 0` | true | true |

The last two rows are the important contrast. B-FEEL changes null, not the empty collection. An empty collection still produces `false` for `some` and `true` for `every`; only a null iteration context forces `false` for both.

If you implement DMN 1.6 B-FEEL, these iteration rules are not in the 1.6 text. They are a 1.7 Beta 1 addition and need to be gated to the 1.7 dialect. The engine gates them by the declared URI: a 1.7 model using the unversioned 1.7 URI gets the 1.7 rules, while a 1.7 model that declares the dated 1.6 URI keeps the 1.6 behaviour.

## What B-FEEL does not change

- **The grammar.** Every B-FEEL expression is a valid FEEL expression. There are no B-FEEL-only syntax forms.
- **Decision tables and hit policies.** A B-FEEL table is still a table. The one indirect effect is through functions: a `C+` output that sums values can differ because `sum()` changed.
- **The type system.** Types, ranges and conversions are the same; only failure results differ.
- **The meaning of null when data is genuinely missing.** B-FEEL does not remove null. It removes null as an error signal.
- **Chapter 10 semantics that chapter 11 does not override.** Most of FEEL behaves identically in both dialects.

## What the engine does

The engine supports FEEL, the DMN 1.6 B-FEEL dialect and the DMN 1.7 Beta 1 B-FEEL dialect. A model that declares the matching B-FEEL URI is built and executed normally. A version/URI mismatch is rejected during definition construction, before any decision runs.

| Piece | Behaviour |
|---|---|
| `parser/DmnExpressionLanguage.cs` | `IsBFeel()` matches the exact 1.6 URI, the unversioned 1.7 URI, the versioned 1.7 URI and any OMG DMN URI ending `/B-FEEL/`. `Resolve()` maps a declaration to `FeelDialect.Feel`, `FeelDialect.BFeel` or `FeelDialect.BFeel17`. |
| `engine/definition/DmnDefinitionFactory.cs` | Accepts the exact 1.6 URI in any model and the 1.7 URI only in a 1.7 model. A version/URI mismatch is rejected with a message naming the correct URI. |
| `engine/definition/ExpressionLanguageInheritance.cs` | The language is stamped on every expression in the model, so a definitions-level default, a boxed expression, a table cell and a BKM body all reach the evaluator with the same dialect. |
| `feel/FeelDialect.cs` | `FeelDialect.BFeel` selects the 1.6 dialect; `FeelDialect.BFeel17` selects the 1.7 dialect. |
| `feel/FeelEvaluator.cs` | Implements the two-valued boolean rules, the arithmetic coercion rules, the warning messages and the 1.7 §11.7 quantified null-collection rule. |
| `feel/functions/FeelBuiltInFunctions.cs` | Applies the typed defaults in B-FEEL mode, including the numeric-list filtering for `sum`, `mean`, `median`, `product` and `stddev`. |
| `feel/FeelEngine.cs` | Exposes the dialect on `Evaluate` and `EvaluateExpression`; a B-FEEL call is evaluated with the B-FEEL evaluator rather than throwing. |
| `engine/execution/context/DmnExecutionContext.cs` | Moves B-FEEL warnings into `Diagnostics` with `ExceptionType = "B-FeelWarning"`. |
| `parser/DmnExpressionLanguageInspector.cs` | Reports `B-FEEL` as supported, so the CLI and testbed do not flag a B-FEEL model as unsupported. |

The engine applies the 1.6 chapter 11 rules to `BFeel` and adds the 1.7 §11.7 rules to `BFeel17`. A 1.7 model that declares the dated 1.6 URI keeps the 1.6 behaviour: `every x in null satisfies x > 0` remains `true`.

## Handling a B-FEEL model

There are four options:

1. **Run it directly.** The CLI, the testbed and the execution API accept a DMN 1.6 or DMN 1.7 Beta 1 B-FEEL model and select the dialect from `expressionLanguage`.
2. **Translate the model to FEEL.** Keep the logic but make the error cases explicit, for example `if x = null then 0 else x`. This is the right choice when the model must run on an older engine.
3. **Use another B-FEEL implementation.** B-FEEL is a published dialect; another engine may implement chapter 11.
4. **Change the model's semantics deliberately.** Removing the `expressionLanguage` attribute turns the model into FEEL, which is not the same model. Do that only after checking that no expression relies on a B-FEEL default.

Do not remove the attribute merely to get the file to load on an older engine. The errors that B-FEEL hides will reappear as nulls, and a decision table may treat those nulls as non-matches.

## Specification caveats

One example in DMN 1.7 Beta 1 §11.7 does not agree with the prose around it:

- The §11.7 table gives `some x in null satisfies x > 0` the B-FEEL result `[]`. The prose says the quantified expression returns `false`, and `some` is a boolean construct, so `false` is the consistent reading.

The arithmetic table is consistent once the precedence of the conversion rules is applied. The rules are ordered string, number, then temporal, so a numeric operand wins over a date operand. That is why `date("2021-01-01") + 7` is `7`: the date is converted through the B-FEEL `number()` function, which yields 0 on failure, and `0 + 7` is 7.

## References

- DMN 1.6 specification, chapter 11 — <https://www.omg.org/spec/DMN/1.6>
- DMN 1.7 Beta 1 specification, chapter 11 — <https://www.omg.org/spec/DMN/>
- DMN 1.6 XSD — <https://www.omg.org/spec/DMN/20240513/DMN16.xsd>
- Engine: `parser/DmnExpressionLanguage.cs`, `engine/definition/DmnDefinitionFactory.cs`, `engine/definition/ExpressionLanguageInheritance.cs`, `feel/FeelDialect.cs`, `feel/eval/FeelBFeelSemantics.cs`, `feel/functions/FeelBuiltInFunctions.cs`
- Canonical tests: `ScratchyDisk.DmnEngine.Test.Shared/unit/v16/Dmn16BFeelEvaluationTests.cs`, `ScratchyDisk.DmnEngine.Test.Shared/unit/v17/DmnParser17Tests.cs`
- [Boxed expressions](boxed-expressions.md) — the XML boxes that carry these expressions
- [FEEL libraries](feel-libraries.md) — DMN 1.7 library declarations and imports
