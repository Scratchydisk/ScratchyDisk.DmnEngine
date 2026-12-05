# Boxed expressions

Most people meet DMN through an editor that offers two kinds of decision logic: a decision table and a literal expression. That makes it easy to assume those are the only options, and that "boxed expression" refers to something more exotic. In the specification, both are boxed expressions. This page covers the full set, the difference between the XML and FEEL forms, and how the engine represents them.

## A decision has one body

A DRD is a graph of decisions, input data, business knowledge models and the requirements between them. Each decision has exactly one piece of decision logic: the expression that produces its output. The DMN specification calls the visual form of that logic a **boxed expression**.

DMN 1.6 §10.2.1:

> A boxed expression is either:
>
> - a decision table
> - a boxed FEEL expression
> - a boxed invocation
> - a boxed context
> - a boxed list
> - a relation
> - a boxed function
> - a boxed conditional
> - a boxed filter, or
> - a boxed iterator
>
> Boxed expressions are defined recursively, i.e., boxed expressions can contain other boxed expressions. The top-level boxed expression corresponds to the decision logic of a single DRG artifact.

The recursion is the important part. A context can contain a nested decision table. A function body can contain a conditional. A list can contain contexts. The top-level box is the decision's logic; everything below it is another box.

```
Decision
└── decision logic (one boxed expression)
    ├── decisionTable
    ├── literalExpression
    ├── context
    │   ├── entry → literalExpression
    │   └── entry → decisionTable
    ├── relation
    ├── list
    ├── invocation
    ├── functionDefinition
    ├── conditional
    ├── for
    ├── some / every
    └── filter
```

## The full set

| Specification term | XML element | What it produces | Engine type |
|---|---|---|---|
| Decision table | `<decisionTable>` | A table of rules with a hit policy | `DmnDecisionTable` (top level), `DmnNestedDecisionTableExpression` (nested) |
| Boxed FEEL expression (literal expression) | `<literalExpression>` | The value of one FEEL expression | `DmnExpressionDecision` (top level), `DmnLiteralBoxedExpression` (nested) |
| Boxed context | `<context>` | A context: named entries plus an optional result entry | `DmnContextBoxedExpression` |
| Relation | `<relation>` | A list of contexts with a shared set of columns | `DmnRelationBoxedExpression` |
| Boxed list | `<list>` | A list of expression values | `DmnListBoxedExpression` |
| Boxed invocation | `<invocation>` | The result of calling a function | `DmnInvocationBoxedExpression` |
| Boxed function | `<functionDefinition>` | A function value | `DmnFunctionDefinitionBoxedExpression` |
| Boxed conditional | `<conditional>` | One of two branches, chosen by a condition | `DmnConditionalBoxedExpression` |
| Boxed filter | `<filter>` | The items of a list that match a predicate | `DmnFilterBoxedExpression` |
| Boxed iterator | `<for>` | The result of mapping a collection | `DmnForBoxedExpression` |
| Boxed iterator | `<some>` | Whether at least one item satisfies a predicate | `DmnSomeBoxedExpression` |
| Boxed iterator | `<every>` | Whether all items satisfy a predicate | `DmnEveryBoxedExpression` |

The specification groups `for`, `some` and `every` under "boxed iterator"; the XML uses three separate elements.

The engine classes live in `ScratchyDisk.DmnEngine/engine/decisions/expression/DmnBoxedExpression.cs`. The recursive construction is in `DmnBoxedExpressionBuilder.cs`; the top-level choice is in `DmnDefinitionFactory.cs`.

## Boxes contain boxes

A context is the clearest example. Each `contextEntry` has an optional variable name and a child expression. The child can be any boxed expression, including a decision table:

```xml
<decision id="discount" name="Discount">
  <variable id="discount_var" name="Discount" typeRef="number"/>
  <context id="discount_ctx">
    <contextEntry>
      <variable id="base_var" name="base" typeRef="number"/>
      <literalExpression id="base_expr"><text>OrderTotal</text></literalExpression>
    </contextEntry>
    <contextEntry>
      <variable id="rate_var" name="rate" typeRef="number"/>
      <decisionTable id="rate_table" hitPolicy="UNIQUE">
        <input id="tier_in">
          <inputExpression id="tier_expr" typeRef="string"><text>CustomerTier</text></inputExpression>
        </input>
        <output id="rate_out" name="rate" typeRef="number"/>
        <rule id="gold_rule">
          <inputEntry id="gold_entry"><text>"gold"</text></inputEntry>
          <outputEntry id="gold_output"><text>0.2</text></outputEntry>
        </rule>
        <rule id="other_rule">
          <inputEntry id="other_entry"><text>-</text></inputEntry>
          <outputEntry id="other_output"><text>0.1</text></outputEntry>
        </rule>
      </decisionTable>
    </contextEntry>
    <contextEntry>
      <literalExpression id="result_expr"><text>base * rate</text></literalExpression>
    </contextEntry>
  </context>
</decision>
```

The context is a `DmnContextBoxedExpression`. Its second entry is a `DmnNestedDecisionTableExpression`. The final entry has no variable, so it is the result of the context. The builder constructs this tree recursively.

## Two ways to write the same logic

DMN has two layers, and confusing them is the usual source of "why does the engine treat this differently?"

**The XML box layer.** The expression is a child element of the decision, context entry or function definition: `<context>`, `<for>`, `<some>`, `<every>`, `<conditional>`, `<filter>`, and so on. Each box has its own structure and its own evaluation code.

**The FEEL text layer.** The expression is text inside `<literalExpression><text>...</text>` or inside a decision-table cell. The XML element is still a literal expression; the text is parsed by the FEEL grammar and evaluated by the FEEL evaluator.

The same semantics can often be written either way:

| Logic | XML box | FEEL text |
|---|---|---|
| Context | `<context>` | `{ base: 1, rate: 0.2 }` |
| List | `<list>` | `[1, 2, 3]` |
| Conditional | `<conditional>` | `if ... then ... else ...` |
| Filter | `<filter>` | `orders[amount > 100]` |
| Iterator | `<for>` | `for x in ... return ...` |
| Quantifier | `<some>` / `<every>` | `some x in ... satisfies ...` / `every x in ... satisfies ...` |
| Invocation | `<invocation>` | `f(1, 2)` or `f(a: 1, b: 2)` |
| Relation | `<relation>` | A list of contexts: `[{ a: 1, b: 2 }, ...]` |

A decision table has no FEEL-text equivalent; it is a table either way. Conversely, a context box is not required to use a context literal, and a context literal does not create a context box.

The engine routes the two layers through different code:

- XML boxes become `DmnBoxedExpression` nodes, built by `DmnBoxedExpressionBuilder`.
- FEEL text is parsed and evaluated by `FeelEvaluator` (through `FeelEngine`).

A decision-table cell is also FEEL text. Input entries are unary tests; output entries are literal expressions. A `for` or `if` inside a cell is text, not a nested box.

## How to tell them apart in a DMN file

1. Find the `<decision>` element.
2. Look at its expression child:
   - `<decisionTable>` or `<literalExpression>`: the two forms most editors expose.
   - `<context>`, `<relation>`, `<list>`, `<invocation>`, `<functionDefinition>`, `<conditional>`, `<for>`, `<some>`, `<every>` or `<filter>`: a generic boxed expression.
3. Inside a box, look at the child expressions. `<contextEntry>` has an optional `<variable>` followed by an expression. `<functionDefinition>` has `<formalParameter>` elements followed by a body expression. Either can contain another box.
4. If the logic is inside `<text>` or a table cell, it is FEEL text, not a box.

The engine's parser DTO mirrors this: `Decision.cs` has separate properties for each expression element, and `DmnBoxedExpressionBuilder` decides which one is present.

## Why this matters for the engine

The engine has three top-level decision types:

- `DmnDecisionTable` for a decision whose logic is a decision table;
- `DmnExpressionDecision` for a decision whose logic is a literal expression;
- `DmnBoxedExpressionDecision` for a decision whose logic is one of the other boxed forms.

That is narrower than the specification's use of "boxed expression", which includes tables and literal expressions. When the code says "boxed expression decision", it usually means "a decision whose body is a context, relation, list, invocation, conditional, iterator or filter."

The distinction also matters for B-FEEL and DMN 1.7. A model that writes `for x in null return x` inside a literal expression runs through `FeelEvaluator`. A model that uses the XML `<for>`, `<some>` or `<every>` box runs through the boxed-expression classes instead. Any B-FEEL null-collection semantics have to be applied to both paths, not just one. See [FEEL and B-FEEL](feel-vs-b-feel.md) for the dialect differences.

## Common misconceptions

- **"A decision table is not a boxed expression."** It is. DMN 1.6 §10.2.1 lists it first, and the XSD puts `decisionTable` in the `expression` substitution group.
- **"A `for` inside a literal expression is a boxed `for`."** No. It is FEEL text. The XML element is still `literalExpression`.
- **"If my editor cannot draw it, the engine cannot run it."** No. The engine parses standard XML; editor support is a separate concern.
- **"All boxed expressions arrived in DMN 1.4."** No. DMN 1.3 already has seven XML expression types: decision table, literal expression, context, relation, list, invocation and function definition. DMN 1.4 added conditional, filter, `for`, `some` and `every`.

## References

- DMN 1.6 specification, §10.2.1 — <https://www.omg.org/spec/DMN/1.6>
- DMN 1.6 XSD — <https://www.omg.org/spec/DMN/20240513/DMN16.xsd>
- DMN 1.3 XSD — <https://www.omg.org/spec/DMN/20191111/DMN13.xsd>
- DMN 1.4 XSD — <https://www.omg.org/spec/DMN/20211108/DMN14.xsd>
- Engine: `engine/decisions/expression/DmnBoxedExpression.cs`, `engine/definition/DmnBoxedExpressionBuilder.cs`, `engine/definition/DmnDefinitionFactory.cs`
- [DMN editors and boxed expressions](dmn-editors.md)
