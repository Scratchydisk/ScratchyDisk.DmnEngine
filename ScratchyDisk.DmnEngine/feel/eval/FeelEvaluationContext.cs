using System.Collections.Generic;

namespace ScratchyDisk.DmnEngine.Feel.Eval
{
    /// <summary>
    /// Evaluation context for FEEL expressions.
    /// Provides a scope chain for variable resolution and supports nested contexts
    /// (e.g. for/in iterations, context expressions, filter expressions).
    /// </summary>
    public class FeelEvaluationContext
    {
        private readonly Dictionary<string, object> variables = new();
        private readonly FeelEvaluationContext parent;
        private readonly List<string> warnings;

        /// <summary>
        /// Warnings raised while evaluating the expression, for example when a
        /// B-FEEL error has been replaced by a type-specific default. Child
        /// scopes share the list with their root context.
        /// </summary>
        public IReadOnlyList<string> Warnings => warnings;

        /// <summary>
        /// Mutable warning sink used by the evaluator. Callers should read
        /// <see cref="Warnings"/> instead.
        /// </summary>
        internal ICollection<string> WarningSink => warnings;

        /// <summary>
        /// Records a non-fatal evaluation warning.
        /// </summary>
        public void AddWarning(string message)
        {
            if (!string.IsNullOrWhiteSpace(message)) warnings.Add(message);
        }

        /// <summary>
        /// Clears collected warnings after the caller has drained them.
        /// </summary>
        public void ClearWarnings() => warnings.Clear();

        /// <summary>
        /// The implicit input value used in unary tests and filter expressions.
        /// In unary tests, this is the decision table input value (the '?' variable).
        /// In filter expressions, this is the current list element ('item').
        /// </summary>
        public object InputValue { get; set; }

        /// <summary>Named item types mapped to FEEL type names (for instance of).</summary>
        public IReadOnlyDictionary<string, string> TypeAliases { get; set; } =
            new Dictionary<string, string>();

        public FeelEvaluationContext(FeelEvaluationContext parent = null)
        {
            this.parent = parent;
            InputValue = parent?.InputValue;
            warnings = parent?.warnings ?? new List<string>();
        }

        /// <summary>
        /// Gets the value of a variable, walking up the scope chain.
        /// Returns null if not found (FEEL semantics: unknown variable = null).
        /// </summary>
        public object GetVariable(string name)
        {
            if (variables.TryGetValue(name, out var value)) return value;
            return parent?.GetVariable(name);
        }

        /// <summary>
        /// Sets a variable in the current scope.
        /// </summary>
        public void SetVariable(string name, object value)
        {
            variables[name] = value;
        }

        /// <summary>
        /// Creates a child scope that inherits from this context.
        /// </summary>
        public FeelEvaluationContext CreateChildScope()
        {
            return new FeelEvaluationContext(this);
        }

        /// <summary>
        /// Checks if a variable exists in the current scope (not parents).
        /// </summary>
        public bool HasLocalVariable(string name) => variables.ContainsKey(name);

        /// <summary>Checks the scope chain for a variable.</summary>
        public bool TryGetVariable(string name, out object value)
        {
            if (variables.TryGetValue(name, out value)) return true;
            if (parent != null) return parent.TryGetVariable(name, out value);
            value = null;
            return false;
        }
    }
}
