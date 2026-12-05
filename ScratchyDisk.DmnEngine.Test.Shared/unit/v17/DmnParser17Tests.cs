using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ScratchyDisk.DmnEngine.Engine.Definition;
using ScratchyDisk.DmnEngine.Engine.Execution.Context;
using ScratchyDisk.DmnEngine.Parser;

namespace ScratchyDisk.DmnEngine.Test.Unit
{
    /// <summary>
    /// Canonical source: OMG DMN 1.7 Beta 1, https://www.omg.org/spec/DMN/1.7/Beta1/PDF,
    /// and the beta XSD (https://www.omg.org/spec/DMN/20260504/DMN.xsd), which declares
    /// the unversioned model namespace and a required definitions/@dmnVersion attribute.
    /// </summary>
    [TestClass]
    [TestCategory("Code tests - parser")]
    [TestCategory("DMN 1.7 preview")]
    public class DmnParser17Tests
    {
        private const string Dmn17 = "https://www.omg.org/spec/DMN/";
        private const string Feel17 = "https://www.omg.org/spec/DMN/FEEL/";
        private const string BFeel17 = "https://www.omg.org/spec/DMN/B-FEEL/";

        private static string Fixture(string name)
        {
            var dir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(dir ?? string.Empty, "dmn", "dmn1.7", name);
        }

        [TestMethod]
        public void Dmn17_DetectVersion_UsesUnversionedNamespace()
        {
            DmnParser.DetectVersion(
                    $"<definitions xmlns=\"{Dmn17}\" dmnVersion=\"1.7\" id=\"d\" name=\"d\" namespace=\"urn:d\"/>")
                .Should().Be(DmnParser.DmnVersionEnum.V1_7);
        }

        [TestMethod]
        public void Dmn17_VersionMetadataReportsPreview()
        {
            DmnVersionInfo.GetMetadataVersion(DmnParser.DmnVersionEnum.V1_7).Should().Be("1.7");
            DmnVersionInfo.GetDisplayName(DmnParser.DmnVersionEnum.V1_7).Should().Contain("1.7");
        }

        [TestMethod]
        public void Dmn17_ParseString17_ParsesLiteralDecisionAndExecutes()
        {
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      $"<definitions xmlns=\"{Dmn17}\" dmnVersion=\"1.7\" id=\"def\" name=\"def\" namespace=\"urn:example\" expressionLanguage=\"{Feel17}\">" +
                      "<decision id=\"d1\" name=\"Greeting\">" +
                      "<variable id=\"v1\" name=\"Greeting\" typeRef=\"string\"/>" +
                      "<literalExpression id=\"le1\"><text>\"hello\"</text></literalExpression>" +
                      "</decision></definitions>";

            var model = DmnParser.ParseString17(xml);

            model.DmnVersion.Should().Be(DmnParser.DmnVersionEnum.V1_7);
            model.DeclaredVersion.Should().Be("1.7");
            model.ExpressionLanguage.Should().Be(Feel17);

            var definition = DmnDefinitionFactory.CreateDmnDefinition(model);
            var result = DmnExecutionContextFactory.CreateExecutionContext(definition)
                .ExecuteDecision("Greeting");

            result.First["Greeting"].Value.Should().Be("hello");
        }

        [TestMethod]
        public void Dmn17_ParseString17_ParsesDecisionTable()
        {
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      $"<definitions xmlns=\"{Dmn17}\" dmnVersion=\"1.7\" id=\"def\" name=\"def\" namespace=\"urn:example\">" +
                      "<inputData id=\"i1\" name=\"Age\"/>" +
                      "<decision id=\"d1\" name=\"Eligible\">" +
                      "<informationRequirement id=\"ir1\"><requiredInput href=\"#i1\"/></informationRequirement>" +
                      "<decisionTable id=\"dt1\" hitPolicy=\"UNIQUE\">" +
                      "<input id=\"in1\"><inputExpression id=\"ie1\" typeRef=\"number\"><text>Age</text></inputExpression></input>" +
                      "<output id=\"out1\" name=\"Eligible\" typeRef=\"boolean\"/>" +
                      "<rule id=\"r1\"><inputEntry id=\"e1\"><text>&gt;= 18</text></inputEntry><outputEntry id=\"o1\"><text>true</text></outputEntry></rule>" +
                      "<rule id=\"r2\"><inputEntry id=\"e2\"><text>&lt; 18</text></inputEntry><outputEntry id=\"o2\"><text>false</text></outputEntry></rule>" +
                      "</decisionTable></decision></definitions>";

            var model = DmnParser.ParseString17(xml);
            var definition = DmnDefinitionFactory.CreateDmnDefinition(model);

            DmnExecutionContextFactory.CreateExecutionContext(definition)
                .WithInputParameter("Age", 20)
                .ExecuteDecision("Eligible")
                .First["Eligible"].Value.Should().Be(true);
            DmnExecutionContextFactory.CreateExecutionContext(definition)
                .WithInputParameter("Age", 16)
                .ExecuteDecision("Eligible")
                .First["Eligible"].Value.Should().Be(false);
        }

        /// <summary>
        /// The 1.7 Beta 1 fixture declares B-FEEL only on definitions, so parsing must
        /// capture it and definition creation must select the B-FEEL 1.7 dialect.
        /// </summary>
        [TestMethod]
        public void Dmn17_BFeelFixtureParsesAndCapturesInheritedLanguage()
        {
            var model = DmnParser.ParseAutoDetect(Fixture("b-feel-null-collections-dmn-1.7-beta.dmn"));

            model.DmnVersion.Should().Be(DmnParser.DmnVersionEnum.V1_7);
            model.DeclaredVersion.Should().Be("1.7");
            model.ExpressionLanguage.Should().Be(BFeel17);
            model.Decisions.Select(d => d.Name).Should()
                .BeEquivalentTo("forNull", "someNull", "everyNull", "inNull");

            var definition = DmnDefinitionFactory.CreateDmnDefinition(model);

            definition.Decisions.Should().ContainKey("forNull");
        }

        /// <summary>
        /// The DMN 1.7 Beta 1 XSD makes definitions/@dmnVersion required. A model that
        /// omits it must be rejected rather than guessed at.
        /// </summary>
        [TestMethod]
        public void Dmn17_ParseString17_RequiresDeclaredVersion()
        {
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      $"<definitions xmlns=\"{Dmn17}\" id=\"def\" name=\"def\" namespace=\"urn:example\">" +
                      "<decision id=\"d1\" name=\"D1\">" +
                      "<variable id=\"v1\" name=\"D1\" typeRef=\"number\"/>" +
                      "<literalExpression id=\"le1\"><text>1</text></literalExpression>" +
                      "</decision></definitions>";

            Action act = () => DmnParser.ParseString17(xml);

            act.Should().Throw<DmnParserException>().WithMessage("*dmnVersion*");
        }

        /// <summary>
        /// A document using the unversioned 1.7 namespace but declaring a different
        /// version is inconsistent and must not be parsed as 1.7.
        /// </summary>
        [TestMethod]
        public void Dmn17_ParseString17_RejectsMismatchedDeclaredVersion()
        {
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      $"<definitions xmlns=\"{Dmn17}\" dmnVersion=\"1.6\" id=\"def\" name=\"def\" namespace=\"urn:example\">" +
                      "<decision id=\"d1\" name=\"D1\">" +
                      "<variable id=\"v1\" name=\"D1\" typeRef=\"number\"/>" +
                      "<literalExpression id=\"le1\"><text>1</text></literalExpression>" +
                      "</decision></definitions>";

            Action act = () => DmnParser.ParseString17(xml);

            act.Should().Throw<DmnParserException>().WithMessage("*1.6*");
        }

        /// <summary>
        /// DMN 1.7 Beta 1 §11.7 gives B-FEEL null-collection semantics.
        /// </summary>
        [TestMethod]
        public void Dmn17_11_7_BFeelNullCollectionSemantics()
        {
            var model = DmnParser.ParseAutoDetect(Fixture("b-feel-null-collections-dmn-1.7-beta.dmn"));
            var definition = DmnDefinitionFactory.CreateDmnDefinition(model);
            var context = DmnExecutionContextFactory.CreateExecutionContext(definition);

            context.ExecuteDecision("forNull").First["forNull"].Value
                .Should().BeAssignableTo<System.Collections.Generic.List<object>>().Which.Should().BeEmpty();
            context.ExecuteDecision("someNull").First["someNull"].Value.Should().Be(false);
            context.ExecuteDecision("everyNull").First["everyNull"].Value.Should().Be(false);
            context.ExecuteDecision("inNull").First["inNull"].Value.Should().Be(false);
        }

        /// <summary>
        /// A 1.7 model that declares the dated 1.6 B-FEEL URI keeps the 1.6
        /// collection semantics: an empty product is true for every.
        /// </summary>
        [TestMethod]
        public void Dmn17_BFeel16UriKeeps16CollectionSemantics()
        {
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      $"<definitions xmlns=\"{Dmn17}\" dmnVersion=\"1.7\" id=\"def\" name=\"def\" namespace=\"urn:example\" expressionLanguage=\"https://www.omg.org/spec/DMN/20240513/B-FEEL/\">" +
                      "<decision id=\"d1\" name=\"D1\">" +
                      "<variable id=\"v1\" name=\"D1\" typeRef=\"boolean\"/>" +
                      "<literalExpression id=\"le1\"><text>every x in null satisfies x &gt; 0</text></literalExpression>" +
                      "</decision></definitions>";

            var model = DmnParser.ParseString17(xml);
            var definition = DmnDefinitionFactory.CreateDmnDefinition(model);
            var result = DmnExecutionContextFactory.CreateExecutionContext(definition)
                .ExecuteDecision("D1");

            result.First["D1"].Value.Should().Be(true);
        }

        /// <summary>
        /// The unversioned 1.7 B-FEEL URI applies clause 11.7: a quantified
        /// expression over a null collection is false for every.
        /// </summary>
        [TestMethod]
        public void Dmn17_11_7_EveryOverNullIsFalse()
        {
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      $"<definitions xmlns=\"{Dmn17}\" dmnVersion=\"1.7\" id=\"def\" name=\"def\" namespace=\"urn:example\" expressionLanguage=\"{BFeel17}\">" +
                      "<decision id=\"d1\" name=\"D1\">" +
                      "<variable id=\"v1\" name=\"D1\" typeRef=\"boolean\"/>" +
                      "<literalExpression id=\"le1\"><text>every x in null satisfies x &gt; 0</text></literalExpression>" +
                      "</decision></definitions>";

            var model = DmnParser.ParseString17(xml);
            var definition = DmnDefinitionFactory.CreateDmnDefinition(model);
            var result = DmnExecutionContextFactory.CreateExecutionContext(definition)
                .ExecuteDecision("D1");

            result.First["D1"].Value.Should().Be(false);
        }
    }
}
