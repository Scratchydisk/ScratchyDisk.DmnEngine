# DMN editors and boxed expressions

If you learned DMN in Camunda Modeler or dmn-js, you have probably authored only two of the ten boxed expression kinds. That is not a gap in your understanding; it is the surface those editors expose. This page maps what they support, what that means for the models you see, and how to author the rest.

## The short version

- **Camunda Desktop Modeler / Camunda Hub** model DMN 1.3. Their documented DMN coverage is decisions with decision tables or literal expressions, plus input data, knowledge sources and business knowledge models.
- **dmn-js** also targets DMN 1.3. It provides the DRD, decision-table and literal-expression editors. Its v18 release includes a `dmn-js-boxed-expression` package, but the editor features in that package currently cover literal expressions and function definitions; boxed contexts are still open pull requests (#1070 and #1042).
- **Neither editor authors the full boxed-expression set.** Contexts, relations, lists, invocations, conditionals, filters and the XML iterator boxes are outside their editing surface.
- **The engine is independent of the editor.** It parses standard DMN XML, so it can execute models authored by other tools, by hand, or by the builder API.

## Coverage

| Boxed expression | Camunda Modeler | dmn-js v18 | Notes |
|---|---|---|---|
| Decision table | Yes | Yes | Dedicated grid editor |
| Literal expression | Yes | Yes | Dedicated text editor |
| Context | No | No | dmn-js context editing is in open PRs |
| Relation | No | No | |
| List | No | No | |
| Invocation | No | No | |
| Function definition | BKM body | BKM body | The BKM element is supported; the generic box editor is not |
| Conditional | No | No | FEEL text only |
| Filter | No | No | FEEL text only |
| `for` | No | No | FEEL text only |
| `some` / `every` | No | No | FEEL text only |

"FEEL text only" means you can write the construct inside a literal expression or a table cell, but you cannot author the corresponding XML box in the editor.

## Version matters

Both editors target **DMN 1.3**. That is the version Camunda's engine consumes and the version dmn-moddle reads and writes. DMN 1.3's XML has seven expression types:

- decision table
- literal expression
- context
- relation
- list
- invocation
- function definition

DMN 1.4 added five more XML expression types:

- conditional
- filter
- `for`
- `some`
- `every`

So a Camunda- or dmn-js-authored file cannot contain an XML `<for>`, `<some>`, `<every>`, `<conditional>` or `<filter>` box at all. If the author used those constructs, they are FEEL text inside a literal expression or table cell. The engine's 1.4+ boxed classes exist for models authored elsewhere.

## What happens when you open a model from another tool

The DRD may render while the decision logic is blank, not drillable, or shown as an unsupported element. That does not mean the model is invalid. It means the editor does not implement that box type.

A quick way to check the model is to look at the XML:

- `<decisionTable>` or `<literalExpression>`: the editor probably handles it.
- `<context>`, `<relation>`, `<list>`, `<invocation>`, `<functionDefinition>`, `<conditional>`, `<for>`, `<some>`, `<every>` or `<filter>`: a generic box the editor may not render.
- Text inside `<literalExpression><text>` or a table cell: FEEL, which the editor handles as text even if it uses `for`, `some`, `every`, `if` or a context literal.

The engine's testbed uses dmn-js for visualisation, so the same limitation applies to its DRD view. The execution API and CLI are unaffected.

## How to author the other constructs

### 1. Use FEEL text in a literal expression

This is the route that works in the editors you already use. Most of the semantics are available as FEEL expressions:

| You want | Write in a literal expression |
|---|---|
| Named intermediate values | `{ base: OrderTotal, rate: 0.2, discount: base * rate }` |
| A literal list | `[1, 2, 3]` |
| A literal table | `[{ a: 1, b: 2 }, { a: 3, b: 4 }]` |
| Conditional | `if CustomerTier = "gold" then 0.2 else 0.1` |
| Iteration | `for x in orders return x.amount` |
| Quantification | `some x in orders satisfies x.amount > 100` |
| Filtering | `orders[amount > 100]` |
| Invocation | `discount(OrderTotal, CustomerTier)` |

This produces a `literalExpression` in the XML, not a `<context>` or `<for>` box. The engine evaluates it through the FEEL evaluator. For many models that is the right trade-off: the logic is editable in the common tools, and the semantics are the same.

### 2. Use a tool that supports generic boxed expressions

Some DMN editors support more of the boxed set. If you need to author the XML structure itself, use a tool that advertises DMN 1.4+ boxed-expression editing, or validate a hand-edited file against the XSD. The engine will execute it either way.

### 3. Hand-edit the XML

The XSD is the contract. Keep element IDs unique, put the expression in the right child element, and validate against the version-specific schema. The [boxed expressions](boxed-expressions.md) page has the element-to-engine mapping.

### 4. Build the definition programmatically

The fluent builder API can create decisions and boxed bodies without XML. This is useful for generated models and tests. See the builder tests under `ScratchyDisk.DmnEngine.Test.Shared/builder/` for examples.

### 5. Execute it anyway

Editor support is not a conformance gate. The CLI (`dmnrunner`) and the execution API can run a model whose box type the editor cannot draw. The TCK measures engine behaviour, not editor coverage.

## A practical rule of thumb

- If the logic fits a grid of rules, use a **decision table**.
- If the logic is one expression, use a **literal expression**.
- If you need named intermediate values and your editor only supports literal expressions, use a **context literal** `{ ... }`.
- If you need a reusable function, use a **BKM** if your editor supports it; otherwise use a function-definition decision or a literal expression that returns a function.
- If you need iteration, quantification, filtering or conditionals, write **FEEL text** in a literal expression unless your editor supports the corresponding XML box.
- If you need the XML box form for portability or tooling, author it in a tool that supports it or hand-edit the XML.

## Caveats

Editor support changes. This page reflects the state in December 2026 and links to the sources below. Check the current documentation before relying on a specific feature.

The `dmn-js-boxed-expression` package name is broader than its current feature set. The package exists and is part of dmn-js v18, but boxed context editing is still in open pull requests. Do not assume the package name means the full set is editable.

Camunda's DMN coverage is documented as decision tables and literal expressions. BKM is a supported DRD element, but its body is edited through the supported logic views, not through a generic box editor.

## References

- Camunda DMN documentation — <https://docs.camunda.io/docs/components/modeler/dmn/>
- dmn-js repository — <https://github.com/bpmn-io/dmn-js>
- dmn-js boxed expression package — <https://github.com/bpmn-io/dmn-js/tree/develop/packages/dmn-js-boxed-expression>
- dmn-js context PRs — <https://github.com/bpmn-io/dmn-js/pull/1070>, <https://github.com/bpmn-io/dmn-js/pull/1042>
- dmn-moddle — <https://github.com/bpmn-io/dmn-moddle>
- DMN 1.3 XSD — <https://www.omg.org/spec/DMN/20191111/DMN13.xsd>
- DMN 1.4 XSD — <https://www.omg.org/spec/DMN/20211108/DMN14.xsd>
- DMN 1.6 XSD — <https://www.omg.org/spec/DMN/20240513/DMN16.xsd>
- [Boxed expressions](boxed-expressions.md)
