using System;
using System.IO;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ScratchyDisk.DmnEngine.Engine.Definition;
using ScratchyDisk.DmnEngine.Parser;

namespace ScratchyDisk.DmnEngine.Test.Unit
{
    /// <summary>
    /// Canonical source: DMN 1.6 §11.1 and the B-FEEL URI
    /// (https://www.omg.org/spec/DMN/20240513/B-FEEL/).
    /// </summary>
    [TestClass]
    [TestCategory("Code tests - parser")]
    [TestCategory("DMN 1.6 conformance")]
    public class Dmn16BFeelDetectionTests
    {
        private const string BFeel = "https://www.omg.org/spec/DMN/20240513/B-FEEL/";

        private static string LiteralModel(string languageAttribute)
        {
            return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                   "<definitions xmlns=\"https://www.omg.org/spec/DMN/20240513/MODEL/\" id=\"def\" name=\"def\" namespace=\"http://example.com\">" +
                   "<decision id=\"d1\" name=\"D1\">" +
                   $"<literalExpression id=\"le1\"{languageAttribute}><text>1</text></literalExpression>" +
                   "<variable id=\"v1\" name=\"D1\" typeRef=\"number\"/></decision></definitions>";
        }

        [TestMethod]
        public void Dmn16_11_1_BFeelLiteralExpressionFailsFast()
        {
            var model = DmnParser.ParseString16(LiteralModel($" expressionLanguage=\"{BFeel}\""));

            Action act = () => DmnDefinitionFactory.CreateDmnDefinition(model);

            act.Should().Throw<DmnParserException>()
                .WithMessage("*B-FEEL*FEEL*");
        }

        [TestMethod]
        public void Dmn16_11_1_FeelLanguageStillWorks()
        {
            var model = DmnParser.ParseString16(LiteralModel(" expressionLanguage=\"FEEL\""));

            var definition = DmnDefinitionFactory.CreateDmnDefinition(model);

            definition.Decisions.Should().ContainKey("D1");
        }

        [TestMethod]
        public void Dmn16_11_1_OmittedLanguageStillWorks()
        {
            var model = DmnParser.ParseString16(LiteralModel(""));

            var definition = DmnDefinitionFactory.CreateDmnDefinition(model);

            definition.Decisions.Should().ContainKey("D1");
        }

        [TestMethod]
        public void Dmn16_11_1_BFeelDecisionTableInputExpressionFailsFast()
        {
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      "<definitions xmlns=\"https://www.omg.org/spec/DMN/20240513/MODEL/\" id=\"def\" name=\"def\" namespace=\"http://example.com\">" +
                      "<inputData id=\"i1\" name=\"Age\" />" +
                      "<decision id=\"d1\" name=\"D1\">" +
                      "<informationRequirement id=\"ir1\"><requiredInput href=\"#i1\" /></informationRequirement>" +
                      "<decisionTable id=\"dt1\" hitPolicy=\"UNIQUE\">" +
                      $"<input id=\"in1\"><inputExpression id=\"ie1\" typeRef=\"number\" expressionLanguage=\"{BFeel}\"><text>Age</text></inputExpression></input>" +
                      "<output id=\"out1\" name=\"D1\" typeRef=\"boolean\" />" +
                      "<rule id=\"r1\"><inputEntry id=\"ie\"><text>&gt;= 18</text></inputEntry><outputEntry id=\"oe\"><text>true</text></outputEntry></rule>" +
                      "</decisionTable></decision></definitions>";
            var model = DmnParser.ParseString16(xml);

            Action act = () => DmnDefinitionFactory.CreateDmnDefinition(model);

            act.Should().Throw<DmnParserException>().WithMessage("*B-FEEL*");
        }

        /// <summary>
        /// DMN 1.6 §13.3: definitions/@expressionLanguage is the default for every
        /// expression in the model. A declaration inherited this way must be rejected
        /// exactly like one written on the element itself.
        /// </summary>
        [TestMethod]
        public void Dmn16_13_3_BFeelInheritedFromDefinitionsFailsFast()
        {
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      $"<definitions xmlns=\"https://www.omg.org/spec/DMN/20240513/MODEL/\" id=\"def\" name=\"def\" namespace=\"http://example.com\" expressionLanguage=\"{BFeel}\">" +
                      "<decision id=\"d1\" name=\"D1\">" +
                      "<variable id=\"v1\" name=\"D1\" typeRef=\"number\"/>" +
                      "<literalExpression id=\"le1\"><text>1</text></literalExpression>" +
                      "</decision></definitions>";
            var model = DmnParser.ParseString16(xml);

            model.ExpressionLanguage.Should().Be(BFeel);

            Action act = () => DmnDefinitionFactory.CreateDmnDefinition(model);

            act.Should().Throw<DmnParserException>()
                .WithMessage("*B-FEEL*FEEL*");
        }

        /// <summary>
        /// An element-level language always wins over the definitions-level default.
        /// </summary>
        [TestMethod]
        public void Dmn16_13_3_ElementLanguageOverridesDefinitionsDefault()
        {
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      $"<definitions xmlns=\"https://www.omg.org/spec/DMN/20240513/MODEL/\" id=\"def\" name=\"def\" namespace=\"http://example.com\" expressionLanguage=\"{BFeel}\">" +
                      "<decision id=\"d1\" name=\"D1\">" +
                      "<variable id=\"v1\" name=\"D1\" typeRef=\"number\"/>" +
                      "<literalExpression id=\"le1\" expressionLanguage=\"FEEL\"><text>1</text></literalExpression>" +
                      "</decision></definitions>";
            var model = DmnParser.ParseString16(xml);

            var definition = DmnDefinitionFactory.CreateDmnDefinition(model);

            definition.Decisions.Should().ContainKey("D1");
        }

        /// <summary>
        /// The inherited default reaches nested boxed expressions, not just decision bodies.
        /// </summary>
        [TestMethod]
        public void Dmn16_13_3_BFeelInheritedIntoBoxedContextFailsFast()
        {
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      $"<definitions xmlns=\"https://www.omg.org/spec/DMN/20240513/MODEL/\" id=\"def\" name=\"def\" namespace=\"http://example.com\" expressionLanguage=\"{BFeel}\">" +
                      "<decision id=\"d1\" name=\"D1\">" +
                      "<variable id=\"v1\" name=\"D1\"/>" +
                      "<context id=\"c1\">" +
                      "<contextEntry id=\"ce1\"><variable id=\"cv\" name=\"x\"/>" +
                      "<literalExpression id=\"le1\"><text>1</text></literalExpression></contextEntry>" +
                      "</context></decision></definitions>";
            var model = DmnParser.ParseString16(xml);

            Action act = () => DmnDefinitionFactory.CreateDmnDefinition(model);

            act.Should().Throw<DmnParserException>().WithMessage("*B-FEEL*");
        }

        /// <summary>
        /// The inherited default reaches business knowledge model bodies.
        /// </summary>
        [TestMethod]
        public void Dmn16_13_3_BFeelInheritedIntoBkmFailsFast()
        {
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      $"<definitions xmlns=\"https://www.omg.org/spec/DMN/20240513/MODEL/\" id=\"def\" name=\"def\" namespace=\"http://example.com\" expressionLanguage=\"{BFeel}\">" +
                      "<businessKnowledgeModel id=\"bkm1\" name=\"BKM\">" +
                      "<variable id=\"bv\" name=\"BKM\"/>" +
                      "<encapsulatedLogic id=\"el1\">" +
                      "<formalParameter id=\"p1\" name=\"x\"/>" +
                      "<literalExpression id=\"le1\"><text>x</text></literalExpression>" +
                      "</encapsulatedLogic></businessKnowledgeModel>" +
                      "<decision id=\"d1\" name=\"D1\">" +
                      "<variable id=\"v1\" name=\"D1\"/>" +
                      "<literalExpression id=\"le2\"><text>BKM(1)</text></literalExpression>" +
                      "</decision></definitions>";
            var model = DmnParser.ParseString16(xml);

            Action act = () => DmnDefinitionFactory.CreateDmnDefinition(model);

            act.Should().Throw<DmnParserException>().WithMessage("*B-FEEL*");
        }

        /// <summary>
        /// DMN 1.7 Beta 1 declares the unversioned B-FEEL URI. It must be recognised as
        /// B-FEEL (and rejected) rather than silently falling back to FEEL.
        /// </summary>
        [TestMethod]
        public void Dmn16_13_3_UnversionedBFeelUriFailsFast()
        {
            const string unversionedBFeel = "https://www.omg.org/spec/DMN/B-FEEL/";
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      $"<definitions xmlns=\"https://www.omg.org/spec/DMN/20240513/MODEL/\" id=\"def\" name=\"def\" namespace=\"http://example.com\" expressionLanguage=\"{unversionedBFeel}\">" +
                      "<decision id=\"d1\" name=\"D1\">" +
                      "<variable id=\"v1\" name=\"D1\" typeRef=\"number\"/>" +
                      "<literalExpression id=\"le1\"><text>1</text></literalExpression>" +
                      "</decision></definitions>";
            var model = DmnParser.ParseString16(xml);

            Action act = () => DmnDefinitionFactory.CreateDmnDefinition(model);

            act.Should().Throw<DmnParserException>().WithMessage("*B-FEEL*");
        }

        /// <summary>
        /// A model without a definitions-level language keeps the existing behaviour:
        /// blank element languages stay FEEL.
        /// </summary>
        [TestMethod]
        public void Dmn16_13_3_OmittedDefinitionsLanguageStaysFeel()
        {
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      "<definitions xmlns=\"https://www.omg.org/spec/DMN/20240513/MODEL/\" id=\"def\" name=\"def\" namespace=\"http://example.com\">" +
                      "<decision id=\"d1\" name=\"D1\">" +
                      "<variable id=\"v1\" name=\"D1\" typeRef=\"number\"/>" +
                      "<literalExpression id=\"le1\"><text>1</text></literalExpression>" +
                      "</decision></definitions>";
            var model = DmnParser.ParseString16(xml);

            var definition = DmnDefinitionFactory.CreateDmnDefinition(model);

            definition.Decisions.Should().ContainKey("D1");
        }

        /// <summary>
        /// An imported model keeps its own default after flattening: the importing model
        /// must not override it, and the inherited B-FEEL declaration must still fail fast.
        /// </summary>
        [TestMethod]
        public void Dmn16_13_3_BFeelInheritedInImportedModelFailsFast()
        {
            var directory = Path.Combine(Path.GetTempPath(), "dmn16-bfeel-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                File.WriteAllText(Path.Combine(directory, "customers.dmn"),
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                    $"<definitions xmlns=\"https://www.omg.org/spec/DMN/20240513/MODEL/\" id=\"customers\" name=\"customers\" namespace=\"https://example.org/customers\" expressionLanguage=\"{BFeel}\">" +
                    "<decision name=\"Greeting\" id=\"d_greeting\">" +
                    "<variable typeRef=\"string\" name=\"Greeting\"/>" +
                    "<literalExpression><text>\"Hello\"</text></literalExpression>" +
                    "</decision></definitions>");

                File.WriteAllText(Path.Combine(directory, "orders.dmn"),
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                    "<definitions xmlns=\"https://www.omg.org/spec/DMN/20240513/MODEL/\" id=\"orders\" name=\"orders\" namespace=\"https://example.org/orders\">" +
                    "<import namespace=\"https://example.org/customers\" name=\"cust\" importType=\"https://www.omg.org/spec/DMN/20240513/MODEL/\"/>" +
                    "<decision name=\"OrderGreeting\" id=\"d_order\">" +
                    "<variable typeRef=\"string\" name=\"OrderGreeting\"/>" +
                    "<literalExpression><text>cust.Greeting</text></literalExpression>" +
                    "</decision></definitions>");

                var set = DmnModelSet.LoadDirectory(directory);

                Action act = () => set.CreateDefinition("https://example.org/orders");

                act.Should().Throw<DmnParserException>().WithMessage("*B-FEEL*");
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
