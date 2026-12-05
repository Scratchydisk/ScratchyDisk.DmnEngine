using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using ScratchyDisk.DmnEngine.Engine.Definition;
using ScratchyDisk.DmnEngine.Engine.Execution.Context;
using ScratchyDisk.DmnEngine.Feel;
using ScratchyDisk.DmnEngine.Feel.Eval;
using ScratchyDisk.DmnEngine.Feel.Parsing;
using ScratchyDisk.DmnEngine.Feel.Types;
using ScratchyDisk.DmnEngine.Parser;

namespace ScratchyDisk.DmnEngine.Test.Unit
{
    /// <summary>
    /// Canonical source: DMN 1.6 §11.2-11.11 B-FEEL semantics and examples.
    /// </summary>
    [TestClass]
    [TestCategory("Code tests - engine")]
    [TestCategory("DMN 1.6 conformance")]
    public class Dmn16BFeelEvaluationTests
    {
        private const string BFeel = "https://www.omg.org/spec/DMN/20240513/B-FEEL/";

        private static object Eval(string expression, FeelDialect dialect = FeelDialect.BFeel,
            FeelEvaluationContext context = null)
        {
            var engine = new FeelEngine();
            var ast = engine.ParseExpression(expression, new FeelScope());
            return engine.Evaluate(ast, context ?? new FeelEvaluationContext(), dialect);
        }

        [TestMethod]
        [DataRow("\"a\" = 1", false)]
        [DataRow("\"a\" < 1", false)]
        [DataRow("\"a\" <= null", false)]
        [DataRow("\"a\" > 1", false)]
        [DataRow("null >= 1", false)]
        [DataRow("not(\"a\")", false)]
        [DataRow("true and \"x\"", false)]
        [DataRow("false or \"x\"", false)]
        [DataRow("\"a\" in [1..100]", false)]
        [DataRow("null between 1 and 100", false)]
        [DataRow("\"a\" != 1", true)]
        [DataRow("matches(\"bad pattern\", \"[0-9\")", false)]
        [DataRow("before(date(\"2021-01-01\"), null)", false)]
        [DataRow("all(true, \"x\", true)", false)]
        [DataRow("any(null)", false)]
        public void Dmn16_11_2_BooleanExamplesReturnTwoValuedResult(string expression, bool expected)
        {
            Eval(expression).Should().Be(expected);
        }

        [TestMethod]
        [DataRow("decimal(\"a\", 0)", 0)]
        [DataRow("round up(\"5.5\", 0)", 0)]
        [DataRow("string length(22)", 0)]
        [DataRow("day of year(\"a\")", 0)]
        [DataRow("count([1, null, 3])", 3)]
        [DataRow("sum([1, null, 3])", 4)]
        [DataRow("sum([1, \"1\", 3])", 4)]
        [DataRow("sum([])", 0)]
        [DataRow("mean([\"a\"])", 0)]
        [DataRow("mean([1, \"a\", 3])", 2)]
        public void Dmn16_11_3_NumericFunctionsReturnNumberDefaults(string expression, int expected)
        {
            Convert.ToDecimal(Eval(expression)).Should().Be(expected);
        }

        [TestMethod]
        [DataRow("lowercase(12)", "")]
        [DataRow("string(null)", "")]
        [DataRow("day of week(\"a\")", "")]
        [DataRow("substring(\"a\", \"z\")", "")]
        public void Dmn16_11_4_StringFunctionsReturnEmptyStringDefaults(string expression, string expected)
        {
            Eval(expression).Should().Be(expected);
        }

        [TestMethod]
        public void Dmn16_11_5_TemporalFunctionsReturnEpochDefaults()
        {
            Eval("time(\"a\")").Should().Be(new FeelTime(0, 0, 0, TimeSpan.Zero));
            Eval("date(null)").Should().Be(new DateOnly(1970, 1, 1));
            Eval("date and time(\"a\")")
                .Should().Be(new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero));
        }

        [TestMethod]
        public void Dmn16_11_6_DurationFunctionsReturnZeroDurations()
        {
            Eval("duration(\"a\")").Should().Be(new FeelYmDuration(0));
            Eval("days and time duration(\"a\")").Should().Be(TimeSpan.Zero);
            Eval("years and months duration(\"a\")").Should().Be(new FeelYmDuration(0));
        }

        [TestMethod]
        public void Dmn16_11_7_CollectionFunctionsReturnEmptyCollectionDefaults()
        {
            Eval("split(\"abc\", 22)").Should().BeEquivalentTo(new List<object>());
            Eval("mode([null, null, null, 1, 1, 2])")
                .Should().BeEquivalentTo(new List<object> { 1m });
        }

        [TestMethod]
        public void Dmn16_11_8_RangeFunctionReturnsEmptyRangeDefault()
        {
            var range = Eval("range(\"x\")").Should().BeOfType<FeelRange>().Subject;

            range.Contains(0m).Should().BeFalse();
        }

        [TestMethod]
        [DataRow("1 + null", 1)]
        [DataRow("null - 6", -6)]
        [DataRow("date(\"2021-01-01\") + 7", 7)]
        [DataRow("22 * \"a\"", 0)]
        [DataRow("null / 22", 0)]
        public void Dmn16_11_9_ArithmeticCoercesToNumberDefaults(string expression, int expected)
        {
            Convert.ToDecimal(Eval(expression)).Should().Be(expected);
        }

        [TestMethod]
        [DataRow("\"The result is: \" + 1", "The result is: 1")]
        [DataRow("5 + \" minutes\"", "5 minutes")]
        [DataRow("\"This is \" + null", "This is ")]
        [DataRow("\"abc\" - 2", "")]
        public void Dmn16_11_9_ArithmeticCoercesToStrings(string expression, string expected)
        {
            Eval(expression).Should().Be(expected);
        }

        [TestMethod]
        public void Dmn16_11_9_StringConcatenationUsesToday()
        {
            Eval("\"Today is \" + today()").Should().BeOfType<string>()
                .Which.Should().StartWith("Today is ");
        }

        [TestMethod]
        public void Dmn16_11_10_DurationMultiplicationUsesZeroDurationDefault()
        {
            Eval("duration(\"P1Y\") * null").Should().Be(new FeelYmDuration(0));
        }

        [TestMethod]
        public void Dmn16_11_11_ExponentiationCoercesBothOperands()
        {
            Convert.ToDecimal(Eval("\"2\" ** 3")).Should().Be(8m);
        }

        [TestMethod]
        [DataRow("\"a\" = 1")]
        [DataRow("1 + null")]
        [DataRow("sum([1, null, 3])")]
        [DataRow("date(null)")]
        [DataRow("split(\"abc\", 22)")]
        [DataRow("days and time duration(\"a\")")]
        [DataRow("years and months duration(\"a\")")]
        public void Dmn16_11_FeelModeStillReturnsNull(string expression)
        {
            Eval(expression, FeelDialect.Feel).Should().BeNull();
        }

        [TestMethod]
        public void Dmn16_11_1_MissingDataStaysNullAndDoesNotWarn()
        {
            var context = new FeelEvaluationContext();
            context.SetVariable("x", null);

            Eval("x", FeelDialect.BFeel, context).Should().BeNull();
            context.Warnings.Should().BeEmpty();
        }

        [TestMethod]
        public void Dmn16_11_BFeelEveryOverNullKeepsFeelCollectionSemantics()
        {
            Eval("every x in null satisfies x > 0", FeelDialect.BFeel).Should().Be(true);
        }

        [TestMethod]
        public void Dmn16_11_1_BFeelErrorAddsWarning()
        {
            var context = new FeelEvaluationContext();

            Eval("\"a\" = 1", FeelDialect.BFeel, context).Should().Be(false);

            context.Warnings.Should().NotBeEmpty();
            context.Warnings.Should().Contain(w => w.Contains("B-FEEL"));
        }

        [TestMethod]
        public void Dmn16_11_1_BFeelModelEvaluatesAndReportsWarnings()
        {
            var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                      $"<definitions xmlns=\"https://www.omg.org/spec/DMN/20240513/MODEL/\" id=\"def\" name=\"def\" namespace=\"http://example.com\" expressionLanguage=\"{BFeel}\">" +
                      "<decision id=\"d1\" name=\"D1\">" +
                      "<variable id=\"v1\" name=\"D1\" typeRef=\"number\"/>" +
                      "<literalExpression id=\"le1\"><text>1 + null</text></literalExpression>" +
                      "</decision></definitions>";
            var definition = DmnDefinitionFactory.CreateDmnDefinition(DmnParser.ParseString16(xml));
            var context = DmnExecutionContextFactory.CreateExecutionContext(definition);

            var result = context.ExecuteDecision("D1");

            result.FirstResultVariables[0].Value.Should().Be(1m);
            context.Diagnostics.Should().Contain(d => d.ExceptionType == "B-FeelWarning");
        }

        [TestMethod]
        public void Dmn16_11_1_BFeelInspectorReportsSupported()
        {
            var xml = $"<definitions xmlns=\"https://www.omg.org/spec/DMN/20240513/MODEL/\" expressionLanguage=\"{BFeel}\"/>";

            var result = DmnExpressionLanguageInspector.Detect(xml);

            result.ExpressionLanguage.Should().Be("B-FEEL");
            result.IsSupported.Should().BeTrue();
        }
    }
}
