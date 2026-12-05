using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ScratchyDisk.DmnEngine.Engine.Definition;
using ScratchyDisk.DmnEngine.Engine.Execution;
using ScratchyDisk.DmnEngine.Engine.Execution.Context;
using ScratchyDisk.DmnEngine.Feel.Libraries;
using ScratchyDisk.DmnEngine.Parser;

namespace ScratchyDisk.DmnEngine.Test.Unit
{
    /// <summary>
    /// Canonical source: DMN 1.7 Beta 1 §10.3.5 FEEL Libraries and §6.3.3 imports.
    /// </summary>
    [TestClass]
    [TestCategory("DMN 1.7 preview")]
    public class FeelLibraryTests
    {
        private const string FeelImportType = "https://www.omg.org/spec/DMN/FEEL/";
        private const string LibraryNamespace = "org.omg.feel.stringUtil";

        private static string Model(string expression, string importType = FeelImportType,
            string location = null)
        {
            var locationAttribute = location == null ? "" : $" locationURI=\"{location}\"";
            return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                   "<definitions xmlns=\"https://www.omg.org/spec/DMN/\" dmnVersion=\"1.7\" " +
                   "id=\"def\" name=\"def\" namespace=\"urn:model\" " +
                   "expressionLanguage=\"https://www.omg.org/spec/DMN/FEEL/\">" +
                   $"<import namespace=\"{LibraryNamespace}\" name=\"myLib\" importType=\"{importType}\"{locationAttribute}/>" +
                   "<decision id=\"d1\" name=\"D1\">" +
                   "<variable id=\"v1\" name=\"D1\" typeRef=\"boolean\"/>" +
                   $"<literalExpression id=\"le1\"><text>{expression}</text></literalExpression>" +
                   "</decision></definitions>";
        }

        private static FeelLibrary StringLibrary()
        {
            var library = new FeelLibrary(LibraryNamespace, "stringLib");
            library.AddFunction("isEmpty", new[] { "str" }, "boolean",
                args => string.IsNullOrEmpty(args[0] as string));
            return library;
        }

        [TestMethod]
        public void Dmn17_10_3_5_ParsesLibraryDeclaration()
        {
            var library = FeelLibraryParser.Parse(@"
namespace org.omg.feel.stringUtil;
stringLib {
    // Checks if str is empty ("" or null).
    function isEmpty(str: string) : boolean;
    // The capitalized str, null if str is null.
    function capitalize(str: string) : string
}");

            library.Namespace.Should().Be(LibraryNamespace);
            library.Name.Should().Be("stringLib");
            library.Functions.Should().HaveCount(2);

            var isEmpty = library.FindFunction("isEmpty");
            isEmpty.Should().NotBeNull();
            isEmpty.Parameters.Should().ContainSingle();
            isEmpty.Parameters[0].Name.Should().Be("str");
            isEmpty.Parameters[0].Type.Should().Be("string");
            isEmpty.ReturnType.Should().Be("boolean");

            library.FindFunction("capitalize").ReturnType.Should().Be("string");
        }

        [TestMethod]
        public void Dmn17_10_3_5_ImportTypeRecognisesFeelLibraries()
        {
            FeelLibraryImport.IsFeelImportType(FeelImportType).Should().BeTrue();
            FeelLibraryImport.IsFeelImportType("https://www.omg.org/spec/DMN/20240513/FEEL/")
                .Should().BeTrue();
            FeelLibraryImport.IsFeelImportType("ONNX").Should().BeFalse();
        }

        [TestMethod]
        public void Dmn17_10_3_5_RegisteredLibraryFunctionIsInvokable()
        {
            var definition = DmnDefinitionFactory.CreateDmnDefinition(
                DmnParser.ParseString17(Model("myLib.isEmpty(\"\")")));
            var context = DmnExecutionContextFactory.CreateExecutionContext(definition,
                options => options.FeelLibraries.Add(StringLibrary()));

            var result = context.ExecuteDecision("D1");

            result.First["D1"].Value.Should().Be(true);
        }

        [TestMethod]
        public void Dmn17_10_3_5_RegisteredLibraryFunctionSupportsNamedArguments()
        {
            var definition = DmnDefinitionFactory.CreateDmnDefinition(
                DmnParser.ParseString17(Model("myLib.isEmpty(str: \"abc\")")));
            var context = DmnExecutionContextFactory.CreateExecutionContext(definition,
                options => options.FeelLibraries.Add(StringLibrary()));

            var result = context.ExecuteDecision("D1");

            result.First["D1"].Value.Should().Be(false);
        }

        [TestMethod]
        public void Dmn17_10_3_5_MissingImplementationFailsOnInvocation()
        {
            var declaration = new FeelLibrary(LibraryNamespace, "stringLib", new[]
            {
                new FeelLibraryFunction("isEmpty",
                    new[] { new FeelLibraryParameter("str", "string") }, "boolean")
            });
            var definition = DmnDefinitionFactory.CreateDmnDefinition(
                DmnParser.ParseString17(Model("myLib.isEmpty(\"abc\")")));
            var context = DmnExecutionContextFactory.CreateExecutionContext(definition,
                options =>
                {
                    options.ErrorHandlingMode = DmnErrorHandlingMode.Strict;
                    options.FeelLibraries.Add(declaration);
                });

            Action act = () => context.ExecuteDecision("D1");

            act.Should().Throw<DmnEvaluationException>()
                .Which.InnerException.Should().BeOfType<ScratchyDisk.DmnEngine.Feel.Eval.FeelEvaluationException>()
                .Which.Message.Should().Contain("no registered implementation");
        }

        [TestMethod]
        public void Dmn17_10_3_5_MissingLibraryRegistrationFailsClearly()
        {
            var definition = DmnDefinitionFactory.CreateDmnDefinition(
                DmnParser.ParseString17(Model("myLib.isEmpty(\"abc\")")));
            var context = DmnExecutionContextFactory.CreateExecutionContext(definition,
                options => options.ErrorHandlingMode = DmnErrorHandlingMode.Strict);

            Action act = () => context.ExecuteDecision("D1");

            act.Should().Throw<DmnEvaluationException>()
                .WithMessage("*no library is registered*");
        }

        [TestMethod]
        public void Dmn17_10_3_5_LocationUriLoadsLibraryDeclaration()
        {
            var directory = Path.Combine(Path.GetTempPath(), "dmn17-feel-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                File.WriteAllText(Path.Combine(directory, "stringLib.feel"), @"
namespace org.omg.feel.stringUtil;
stringLib {
    function isEmpty(str: string) : boolean
}");
                var modelPath = Path.Combine(directory, "model.dmn");
                File.WriteAllText(modelPath, Model("myLib.isEmpty(\"\")", location: "stringLib.feel"));

                var model = DmnParser.ParseAutoDetect(modelPath);
                var definition = DmnDefinitionFactory.CreateDmnDefinition(model);

                definition.FeelLibraryImports.Should().ContainSingle();
                var declaration = definition.FeelLibraryImports[0].Library;
                declaration.Should().NotBeNull();
                declaration.FindFunction("isEmpty").Implementation = args => string.IsNullOrEmpty(args[0] as string);

                var result = DmnExecutionContextFactory.CreateExecutionContext(definition)
                    .ExecuteDecision("D1");

                result.First["D1"].Value.Should().Be(true);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [TestMethod]
        public void Dmn17_10_3_5_ModelSetIndexesFeelLibrariesByNamespace()
        {
            var directory = Path.Combine(Path.GetTempPath(), "dmn17-feel-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                File.WriteAllText(Path.Combine(directory, "stringLib.feel"), @"
namespace org.omg.feel.stringUtil;
stringLib {
    function isEmpty(str: string) : boolean
}");
                File.WriteAllText(Path.Combine(directory, "model.dmn"), Model("myLib.isEmpty(\"abc\")"));

                var set = DmnModelSet.LoadDirectory(directory);
                var definition = set.CreateDefinition("urn:model");

                definition.FeelLibraryImports.Should().ContainSingle();
                definition.FeelLibraryImports[0].Library.Should().NotBeNull();
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [TestMethod]
        public void Dmn17_10_3_5_LoaderDiscoversProviderAssembly()
        {
            var libraries = FeelLibraryLoader.LoadFromAssembly(
                typeof(FeelLibraryTests).Assembly.Location);

            libraries.Should().Contain(library => library.Namespace == "org.omg.feel.test");
        }

        [TestMethod]
        public void Dmn17_10_3_5_ImportedModelFeelLibraryIsBound()
        {
            var directory = Path.Combine(Path.GetTempPath(), "dmn17-feel-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                File.WriteAllText(Path.Combine(directory, "stringLib.feel"), @"
namespace org.omg.feel.stringUtil;
stringLib {
    function isEmpty(str: string) : boolean
}");

                File.WriteAllText(Path.Combine(directory, "customers.dmn"),
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                    "<definitions xmlns=\"https://www.omg.org/spec/DMN/\" dmnVersion=\"1.7\" " +
                    "id=\"customers\" name=\"customers\" namespace=\"urn:customers\" " +
                    "expressionLanguage=\"https://www.omg.org/spec/DMN/FEEL/\">" +
                    $"<import namespace=\"{LibraryNamespace}\" name=\"myLib\" " +
                    "importType=\"https://www.omg.org/spec/DMN/FEEL/\" locationURI=\"stringLib.feel\"/>" +
                    "<decision name=\"Greeting\" id=\"d_greeting\">" +
                    "<variable typeRef=\"boolean\" name=\"Greeting\"/>" +
                    "<literalExpression><text>myLib.isEmpty(\"\")</text></literalExpression>" +
                    "</decision></definitions>");

                File.WriteAllText(Path.Combine(directory, "orders.dmn"),
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                    "<definitions xmlns=\"https://www.omg.org/spec/DMN/\" dmnVersion=\"1.7\" " +
                    "id=\"orders\" name=\"orders\" namespace=\"urn:orders\" " +
                    "expressionLanguage=\"https://www.omg.org/spec/DMN/FEEL/\">" +
                    "<import namespace=\"urn:customers\" name=\"cust\" importType=\"https://www.omg.org/spec/DMN/\"/>" +
                    "<decision name=\"OrderGreeting\" id=\"d_order\">" +
                    "<informationRequirement id=\"ir1\"><requiredDecision href=\"urn:customers#d_greeting\"/></informationRequirement>" +
                    "<variable typeRef=\"boolean\" name=\"OrderGreeting\"/>" +
                    "<literalExpression><text>cust.Greeting</text></literalExpression>" +
                    "</decision></definitions>");

                var set = DmnModelSet.LoadDirectory(directory);
                var definition = set.CreateDefinition("urn:orders");

                var libraryImport = definition.FeelLibraryImports
                    .Single(import => import.Namespace == LibraryNamespace);
                libraryImport.Library.Should().NotBeNull();
                libraryImport.Library.SetImplementation("isEmpty",
                    args => string.IsNullOrEmpty(args[0] as string));

                var context = DmnExecutionContextFactory.CreateExecutionContext(definition,
                    options => options.ErrorHandlingMode = DmnErrorHandlingMode.Strict);
                var result = context.ExecuteDecision("OrderGreeting");
                context.Diagnostics.Should().BeEmpty();

                result.First["OrderGreeting"].Value.Should().Be(true);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
    }
}

/// <summary>
/// Test-only FEEL library provider used by <see cref="FeelLibraryTests"/>.
/// </summary>
public sealed class TestFeelLibraryProvider : IFeelLibraryProvider
{
    public System.Collections.Generic.IEnumerable<FeelLibrary> GetLibraries()
    {
        var library = new FeelLibrary("org.omg.feel.test", "testLib");
        library.AddFunction("identity", new[] { "value" }, "Any", args => args[0]);
        yield return library;
    }
}
