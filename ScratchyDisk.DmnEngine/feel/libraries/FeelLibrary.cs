using System;
using System.Collections.Generic;
using System.Linq;
using ScratchyDisk.DmnEngine.Feel.Eval;
using ScratchyDisk.DmnEngine.Feel.Types;

namespace ScratchyDisk.DmnEngine.Feel.Libraries
{
    /// <summary>
    /// A formal parameter declared by a FEEL library function.
    /// </summary>
    public sealed class FeelLibraryParameter
    {
        public string Name { get; }
        public string Type { get; }

        public FeelLibraryParameter(string name, string type)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("A FEEL library parameter needs a name", nameof(name));

            Name = name.Trim();
            Type = string.IsNullOrWhiteSpace(type) ? "Any" : type.Trim();
        }
    }

    /// <summary>
    /// A FEEL library function declaration. The declaration supplies the name,
    /// parameter names and types, and the return type. The implementation is
    /// platform-specific and is attached by the host.
    /// </summary>
    public sealed class FeelLibraryFunction
    {
        public string Name { get; }
        public IReadOnlyList<FeelLibraryParameter> Parameters { get; }
        public string ReturnType { get; }

        /// <summary>
        /// Platform-specific implementation. A declaration without an
        /// implementation can still be imported and inspected; invoking it
        /// throws a clear evaluation error.
        /// </summary>
        public Func<object[], object> Implementation { get; set; }

        public FeelLibraryFunction(string name, IReadOnlyList<FeelLibraryParameter> parameters,
            string returnType, Func<object[], object> implementation = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("A FEEL library function needs a name", nameof(name));

            Name = name.Trim();
            Parameters = parameters ?? Array.Empty<FeelLibraryParameter>();
            ReturnType = string.IsNullOrWhiteSpace(returnType) ? "Any" : returnType.Trim();
            Implementation = implementation;
        }

        /// <summary>
        /// Creates the FEEL function value used by the evaluator.
        /// </summary>
        public FeelFunction ToFeelFunction()
        {
            var parameterNames = Parameters.Select(parameter => parameter.Name).ToList();
            var parameterTypes = Parameters.Select(parameter => parameter.Type).ToList();

            return new FeelFunction(Name, parameterNames, args =>
            {
                if (args.Length != Parameters.Count)
                {
                    throw new FeelEvaluationException(
                        $"FEEL library function '{Name}' expects {Parameters.Count} argument(s) but got {args.Length}.");
                }

                if (Implementation == null)
                {
                    throw new FeelEvaluationException(
                        $"FEEL library function '{Name}' has no registered implementation.");
                }

                return Implementation(args);
            }, parameterTypes, validateArity: true);
        }
    }

    /// <summary>
    /// A DMN 1.7 FEEL library: a namespace, a library name and a set of function
    /// declarations (DMN 1.7 section 10.3.5).
    /// </summary>
    public sealed class FeelLibrary
    {
        private readonly List<FeelLibraryFunction> functions = new();

        public string Namespace { get; }
        public string Name { get; }
        public IReadOnlyList<FeelLibraryFunction> Functions => functions;

        public FeelLibrary(string libraryNamespace, string name,
            IEnumerable<FeelLibraryFunction> functions = null)
        {
            if (string.IsNullOrWhiteSpace(libraryNamespace))
                throw new ArgumentException("A FEEL library needs a namespace", nameof(libraryNamespace));
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("A FEEL library needs a name", nameof(name));

            Namespace = libraryNamespace.Trim();
            Name = name.Trim();

            if (functions == null) return;
            foreach (var function in functions) AddFunction(function);
        }

        /// <summary>
        /// Finds a function by name, or null when it is not declared.
        /// </summary>
        public FeelLibraryFunction FindFunction(string functionName) =>
            functions.FirstOrDefault(function =>
                string.Equals(function.Name, functionName, StringComparison.Ordinal));

        /// <summary>
        /// Adds a parsed function declaration.
        /// </summary>
        public FeelLibraryFunction AddFunction(FeelLibraryFunction function)
        {
            if (function == null) throw new ArgumentNullException(nameof(function));
            if (FindFunction(function.Name) != null)
                throw new ArgumentException($"Duplicate FEEL library function '{function.Name}'", nameof(function));

            functions.Add(function);
            return function;
        }

        /// <summary>
        /// Adds a function declaration with parameter names only.
        /// </summary>
        public FeelLibraryFunction AddFunction(string functionName, IEnumerable<string> parameterNames,
            string returnType, Func<object[], object> implementation = null)
        {
            var parameters = (parameterNames ?? Array.Empty<string>())
                .Select(name => new FeelLibraryParameter(name, "Any"))
                .ToList();
            return AddFunction(new FeelLibraryFunction(functionName, parameters, returnType, implementation));
        }

        /// <summary>
        /// Attaches an implementation to an existing declaration.
        /// </summary>
        public void SetImplementation(string functionName, Func<object[], object> implementation)
        {
            var function = FindFunction(functionName)
                           ?? throw new ArgumentException(
                               $"FEEL library '{Namespace}' has no function '{functionName}'",
                               nameof(functionName));
            function.Implementation = implementation;
        }
    }
}
