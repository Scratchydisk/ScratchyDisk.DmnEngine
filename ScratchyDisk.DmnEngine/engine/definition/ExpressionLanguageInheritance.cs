using System;
using System.Collections.Generic;
using System.Linq;
using ScratchyDisk.DmnEngine.Parser.Dto;

namespace ScratchyDisk.DmnEngine.Engine.Definition
{
    /// <summary>
    /// Applies DMN <c>expressionLanguage</c> inheritance: the language declared on
    /// <c>definitions</c> is the default for every expression in that model, while an
    /// explicitly declared element language always wins. A missing value means FEEL.
    /// </summary>
    /// <remarks>
    /// The default is materialized into blank <see cref="Expression.Language"/> slots before
    /// validation and definition building, so downstream code keeps working with the element
    /// value only. This matters for model imports: each model is stamped with its own default
    /// before flattening, otherwise an imported default would be lost and an unsupported
    /// language could be silently evaluated as FEEL.
    /// </remarks>
    internal static class ExpressionLanguageInheritance
    {
        /// <summary>
        /// Fills every blank expression language in the model with the model's own default.
        /// No-op when the model declares no default. Only fills blanks, never overrides.
        /// Idempotent.
        /// </summary>
        public static void ApplyDefaults(DmnModel source)
        {
            var defaultLanguage = source?.ExpressionLanguage;
            if (string.IsNullOrWhiteSpace(defaultLanguage)) return;
            defaultLanguage = defaultLanguage.Trim();

            ForEachExpression(source, expression =>
            {
                if (string.IsNullOrWhiteSpace(expression.Language))
                    expression.Language = defaultLanguage;
            });
        }

        /// <summary>
        /// Visits every expression declared in the model, including the expressions nested in
        /// boxed constructs, business knowledge model bodies and decision tables.
        /// </summary>
        public static void ForEachExpression(DmnModel source, Action<Expression> visit)
        {
            if (source == null || visit == null) return;

            foreach (var decision in source.Decisions ?? Enumerable.Empty<Decision>())
            {
                VisitContainer(decision, visit);
                VisitTable(decision.DecisionTable, visit);
            }

            foreach (var bkm in source.BusinessKnowledgeModels ?? Enumerable.Empty<BusinessKnowledgeModel>())
                VisitFunction(bkm.EncapsulatedLogic, visit);
        }

        private static void VisitExpression(Expression expression, Action<Expression> visit)
        {
            if (expression != null) visit(expression);
        }

        private static void VisitContainer(IBoxedExpressionContainer container, Action<Expression> visit)
        {
            if (container == null) return;

            VisitExpression(container.Expression, visit);
            VisitFunction(container.FunctionDefinition, visit);
            VisitTable(container.DecisionTable, visit);

            if (container.Context != null)
                foreach (var entry in container.Context.Entries ?? Enumerable.Empty<ContextEntry>())
                    VisitContainer(entry, visit);

            if (container.Relation != null)
                foreach (var row in container.Relation.Rows ?? Enumerable.Empty<RelationRow>())
                    foreach (var cell in row.Expressions ?? Enumerable.Empty<Expression>())
                        VisitExpression(cell, visit);

            if (container.List != null)
                foreach (var item in container.List.Expressions ?? Enumerable.Empty<Expression>())
                    VisitExpression(item, visit);

            if (container.Invocation != null)
            {
                VisitExpression(container.Invocation.Function, visit);
                foreach (var binding in container.Invocation.Bindings ?? Enumerable.Empty<InvocationBinding>())
                    VisitExpression(binding.Expression, visit);
            }

            VisitContainer(container.Conditional?.If, visit);
            VisitContainer(container.Conditional?.Then, visit);
            VisitContainer(container.Conditional?.Else, visit);

            VisitContainer(container.For?.In, visit);
            VisitContainer(container.For?.Return, visit);

            VisitContainer(container.Some?.In, visit);
            VisitContainer(container.Some?.Satisfies, visit);

            VisitContainer(container.Every?.In, visit);
            VisitContainer(container.Every?.Satisfies, visit);

            VisitContainer(container.Filter?.In, visit);
            VisitContainer(container.Filter?.Match, visit);
        }

        private static void VisitFunction(FunctionDefinition function, Action<Expression> visit)
        {
            if (function == null) return;

            VisitExpression(function.Expression, visit);
            VisitFunction(function.Body, visit);
            VisitTable(function.DecisionTable, visit);

            if (function.Context != null)
                foreach (var entry in function.Context.Entries ?? Enumerable.Empty<ContextEntry>())
                    VisitContainer(entry, visit);

            if (function.Relation != null)
                foreach (var row in function.Relation.Rows ?? Enumerable.Empty<RelationRow>())
                    foreach (var cell in row.Expressions ?? Enumerable.Empty<Expression>())
                        VisitExpression(cell, visit);

            if (function.List != null)
                foreach (var item in function.List.Expressions ?? Enumerable.Empty<Expression>())
                    VisitExpression(item, visit);

            if (function.Invocation != null)
            {
                VisitExpression(function.Invocation.Function, visit);
                foreach (var binding in function.Invocation.Bindings ?? Enumerable.Empty<InvocationBinding>())
                    VisitExpression(binding.Expression, visit);
            }

            VisitContainer(function.Conditional?.If, visit);
            VisitContainer(function.Conditional?.Then, visit);
            VisitContainer(function.Conditional?.Else, visit);

            VisitContainer(function.For?.In, visit);
            VisitContainer(function.For?.Return, visit);

            VisitContainer(function.Some?.In, visit);
            VisitContainer(function.Some?.Satisfies, visit);

            VisitContainer(function.Every?.In, visit);
            VisitContainer(function.Every?.Satisfies, visit);

            VisitContainer(function.Filter?.In, visit);
            VisitContainer(function.Filter?.Match, visit);
        }

        private static void VisitTable(DecisionTable table, Action<Expression> visit)
        {
            if (table == null) return;

            foreach (var input in table.Inputs ?? Enumerable.Empty<DecisionTableInput>())
                VisitExpression(input.InputExpression, visit);

            foreach (var rule in table.Rules ?? Enumerable.Empty<DecisionRule>())
            {
                foreach (var entry in rule.InputEntries ?? Enumerable.Empty<Expression>())
                    VisitExpression(entry, visit);
                foreach (var entry in rule.OutputEntries ?? Enumerable.Empty<Expression>())
                    VisitExpression(entry, visit);
            }
        }
    }
}
