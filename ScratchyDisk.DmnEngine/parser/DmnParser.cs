using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Xml;
using System.Xml.Serialization;
using NLog;
using ScratchyDisk.DmnEngine.Parser.Dto;
using ScratchyDisk.DmnEngine.Parser.Dto.Diagram;
using ScratchyDisk.DmnEngine.Utils;

namespace ScratchyDisk.DmnEngine.Parser
{
    /// <summary>
    /// DMN Model XML parser
    /// </summary>
    public class DmnParser
    {
        private const string DefinitionsElement = "definitions";
        /// <summary>
        /// XML namespace for DMN 1.1 documents
        /// </summary>
        public const string XmlNamespaceDmn11 = "http://www.omg.org/spec/DMN/20151101/dmn.xsd";
        /// <summary>
        /// XML namespace for DMN 1.3 documents
        /// </summary>
        public const string XmlNamespaceDmn13 = "https://www.omg.org/spec/DMN/20191111/MODEL/";
        /// <summary>
        /// XML namespace for DMN 1.4 documents
        /// </summary>
        public const string XmlNamespaceDmn14 = "https://www.omg.org/spec/DMN/20211108/MODEL/";
        /// <summary>
        /// XML namespace for DMN 1.5 documents
        /// </summary>
        public const string XmlNamespaceDmn15 = "https://www.omg.org/spec/DMN/20230324/MODEL/";
        /// <summary>
        /// XML namespace for DMN 1.6 documents
        /// </summary>
        public const string XmlNamespaceDmn16 = "https://www.omg.org/spec/DMN/20240513/MODEL/";
        /// <summary>
        /// XML namespace for DMN 1.7 documents. DMN 1.7 Beta 1 uses an unversioned
        /// namespace; the model also carries a required dmnVersion attribute.
        /// </summary>
        public const string XmlNamespaceDmn17 = "https://www.omg.org/spec/DMN/";

        /// <summary>
        /// DMNDI namespace for DMN 1.3 documents
        /// </summary>
        internal const string XmlNamespaceDmndi13 = "https://www.omg.org/spec/DMN/20191111/DMNDI/";
        /// <summary>
        /// DMNDI namespace for DMN 1.4 documents
        /// </summary>
        internal const string XmlNamespaceDmndi14 = "https://www.omg.org/spec/DMN/20211108/DMNDI/";
        /// <summary>
        /// DMNDI namespace for DMN 1.5 documents
        /// </summary>
        internal const string XmlNamespaceDmndi15 = "https://www.omg.org/spec/DMN/20230324/DMNDI/";
        /// <summary>
        /// DMNDI namespace for DMN 1.7 documents. DMN 1.7 Beta 1 uses an unversioned
        /// Diagram Interchange namespace.
        /// </summary>
        internal const string XmlNamespaceDmndi17 = "https://www.omg.org/spec/DMN/DMNDI/";

        /// <summary>
        /// DMN standard version to be used by <see cref="DmnParser"/>
        /// </summary>
        [SuppressMessage("ReSharper", "InconsistentNaming")]
        public enum DmnVersionEnum
        {
            /// <summary>
            /// DMN version 1.1
            /// </summary>
            V1_1,
            /// <summary>
            /// DMN version 1.3
            /// </summary>
            V1_3,
            /// <summary>
            /// DMN version 1.3 with extensions
            /// </summary>
            V1_3ext,
            /// <summary>
            /// DMN version 1.4
            /// </summary>
            V1_4,
            /// <summary>
            /// DMN version 1.5
            /// </summary>
            V1_5,
            /// <summary>
            /// DMN version 1.6
            /// </summary>
            V1_6,
            /// <summary>
            /// DMN version 1.7 (Beta 1; preview support)
            /// </summary>
            V1_7
        }

        internal static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// DMN Model XML serializer for DMN v1.1
        /// </summary>
        /// <summary>
        /// Reader settings for DMN XML: DTD processing is prohibited and no resolver is
        /// used, so a document cannot pull in external entities or files.
        /// </summary>
        private static readonly XmlReaderSettings ReaderSettings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };

        protected static readonly XmlSerializer DmnDefinitionsSerializer = new XmlSerializer(
            typeof(DmnModel), null, new Type[] { },
            defaultNamespace: XmlNamespaceDmn11, root: new XmlRootAttribute(DefinitionsElement) { Namespace = XmlNamespaceDmn11 }
            );

        /// <summary>
        /// DMN Model XML serializer for DMN v1.3
        /// </summary>
        protected static readonly XmlSerializer DmnDefinitionsSerializer13 = new XmlSerializer(
            typeof(DmnModel), null, new Type[] { },
            defaultNamespace: XmlNamespaceDmn13, root: new XmlRootAttribute(DefinitionsElement) { Namespace = XmlNamespaceDmn13 }
            );

        /// <summary>
        /// Creates a DMN Model XML serializer with version-specific DMNDI namespace overrides
        /// </summary>
        private static XmlSerializer CreateDmnSerializer(string modelNamespace, string dmndiNamespace)
        {
            var overrides = new XmlAttributeOverrides();

            var diExtAttrs = new XmlAttributes();
            diExtAttrs.XmlElements.Add(new XmlElementAttribute("DMNDI") { Namespace = dmndiNamespace });
            overrides.Add(typeof(DmnModel), nameof(DmnModel.DiagramExtension), diExtAttrs);

            var diagramsAttrs = new XmlAttributes();
            diagramsAttrs.XmlElements.Add(new XmlElementAttribute("DMNDiagram") { Namespace = dmndiNamespace });
            overrides.Add(typeof(DmnDi), nameof(DmnDi.Diagrams), diagramsAttrs);

            var shapesAttrs = new XmlAttributes();
            shapesAttrs.XmlElements.Add(new XmlElementAttribute("DMNShape") { Namespace = dmndiNamespace });
            overrides.Add(typeof(Diagram), nameof(Diagram.Shapes), shapesAttrs);

            var edgesAttrs = new XmlAttributes();
            edgesAttrs.XmlElements.Add(new XmlElementAttribute("DMNEdge") { Namespace = dmndiNamespace });
            overrides.Add(typeof(Diagram), nameof(Diagram.Edges), edgesAttrs);

            return new XmlSerializer(
                typeof(DmnModel), overrides, new Type[] { },
                defaultNamespace: modelNamespace,
                root: new XmlRootAttribute(DefinitionsElement) { Namespace = modelNamespace });
        }

        /// <summary>
        /// DMN Model XML serializer for DMN v1.4
        /// </summary>
        protected static readonly XmlSerializer DmnDefinitionsSerializer14 = CreateDmnSerializer(XmlNamespaceDmn14, XmlNamespaceDmndi14);

        /// <summary>
        /// DMN Model XML serializer for DMN v1.5
        /// </summary>
        protected static readonly XmlSerializer DmnDefinitionsSerializer15 = CreateDmnSerializer(XmlNamespaceDmn15, XmlNamespaceDmndi15);

        /// <summary>
        /// DMN Model XML serializer for DMN v1.6.
        /// DMN 1.6 continues to import the DMN 1.5 Diagram Interchange namespace.
        /// </summary>
        protected static readonly XmlSerializer DmnDefinitionsSerializer16 = CreateDmnSerializer(XmlNamespaceDmn16, XmlNamespaceDmndi15);

        /// <summary>
        /// DMN Model XML serializer for DMN v1.7 (Beta 1). The beta uses unversioned
        /// model and Diagram Interchange namespaces.
        /// </summary>
        protected static readonly XmlSerializer DmnDefinitionsSerializer17 = CreateDmnSerializer(XmlNamespaceDmn17, XmlNamespaceDmndi17);

        /// <summary>
        /// Parse the <paramref name="filePath">file</paramref> with DMN Model XML definition based on <see cref="DmnVersionEnum.V1_3">DMN standard version 1.3</see>.
        /// </summary>
        /// <param name="filePath">Path to the file to be parsed</param>
        /// <returns> Parsed DMN Model</returns>
        /// <exception cref="DmnParserException">Missing file path (<paramref name="filePath"/> is null or empty)</exception>
        /// <exception cref="DmnParserException">File doesn't exist</exception>
        /// <exception cref="DmnParserException">Can't parse file</exception>
        public static DmnModel Parse13(string filePath)
        {
            return Parse(filePath, DmnVersionEnum.V1_3);
        }

        /// <summary>
        /// Parse the <paramref name="filePath">file</paramref> with DMN Model XML definition based on <see cref="DmnVersionEnum.V1_3">DMN standard version 1.3 with extensions</see>.
        /// </summary>
        /// <param name="filePath">Path to the file to be parsed</param>
        /// <returns> Parsed DMN Model</returns>
        /// <exception cref="DmnParserException">Missing file path (<paramref name="filePath"/> is null or empty)</exception>
        /// <exception cref="DmnParserException">File doesn't exist</exception>
        /// <exception cref="DmnParserException">Can't parse file</exception>
        // ReSharper disable once InconsistentNaming
        public static DmnModel Parse13ext(string filePath)
        {
            return Parse(filePath, DmnVersionEnum.V1_3ext);
        }

        /// <summary>
        /// Parse the <paramref name="filePath">file</paramref> with DMN Model XML definition based on <see cref="DmnVersionEnum.V1_4">DMN standard version 1.4</see>.
        /// </summary>
        /// <param name="filePath">Path to the file to be parsed</param>
        /// <returns>Parsed DMN Model</returns>
        public static DmnModel Parse14(string filePath)
        {
            return Parse(filePath, DmnVersionEnum.V1_4);
        }

        /// <summary>
        /// Parse the <paramref name="filePath">file</paramref> with DMN Model XML definition based on <see cref="DmnVersionEnum.V1_5">DMN standard version 1.5</see>.
        /// </summary>
        /// <param name="filePath">Path to the file to be parsed</param>
        /// <returns>Parsed DMN Model</returns>
        public static DmnModel Parse15(string filePath)
        {
            return Parse(filePath, DmnVersionEnum.V1_5);
        }
        /// <summary>
        /// Parse the <paramref name="filePath">file</paramref> with DMN Model XML definition based on <see cref="DmnVersionEnum.V1_6">DMN standard version 1.6</see>.
        /// </summary>
        /// <param name="filePath">Path to the file to be parsed</param>
        /// <returns>Parsed DMN Model</returns>
        public static DmnModel Parse16(string filePath)
        {
            return Parse(filePath, DmnVersionEnum.V1_6);
        }

        /// <summary>
        /// Parse the <paramref name="filePath">file</paramref> with DMN Model XML definition based on <see cref="DmnVersionEnum.V1_7">DMN standard version 1.7</see>.
        /// DMN 1.7 is a preview: only the model structure is supported, not its new semantics.
        /// </summary>
        /// <param name="filePath">Path to the file to be parsed</param>
        /// <returns>Parsed DMN Model</returns>
        /// <exception cref="DmnParserException">Missing file path (<paramref name="filePath"/> is null or empty)</exception>
        /// <exception cref="DmnParserException">File doesn't exist</exception>
        /// <exception cref="DmnParserException">Can't parse file</exception>
        public static DmnModel Parse17(string filePath)
        {
            return Parse(filePath, DmnVersionEnum.V1_7);
        }

        /// <summary>
        /// Rejects unsupported optional DMN 1.6 features that are not represented in the DTO model.
        /// </summary>
        private static void ValidateUnsupportedFeatures(string xmlContent)
        {
            try
            {
                using var reader = XmlReader.Create(new StringReader(xmlContent));
                while (reader.Read())
                {
                    if (reader.NodeType != XmlNodeType.Element) continue;
                    if (string.Equals(reader.GetAttribute("kind"), DmnExpressionLanguage.Onnx, StringComparison.OrdinalIgnoreCase))
                    {
                        throw Logger.Fatal<DmnParserException>(
                            "ONNX external functions are not supported. ONNX is optional for DMN 1.6 Level 3 conformance and is not implemented.");
                    }
                }
            }
            catch (XmlException)
            {
                // Leave malformed XML to the normal parser error path.
            }
        }
        /// <summary>
        /// Detects the DMN version from the root element namespace of the given XML content.
        /// </summary>
        /// <param name="xmlContent">DMN XML content</param>
        /// <returns>Detected DMN version</returns>
        /// <exception cref="DmnParserException">Unknown namespace or missing definitions element</exception>
        public static DmnVersionEnum DetectVersion(string xmlContent)
        {
            using var reader = XmlReader.Create(new StringReader(xmlContent));
            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.Element && reader.LocalName == DefinitionsElement)
                {
                    return reader.NamespaceURI switch
                    {
                        XmlNamespaceDmn11 => DmnVersionEnum.V1_1,
                        XmlNamespaceDmn13 => DmnVersionEnum.V1_3,
                        XmlNamespaceDmn14 => DmnVersionEnum.V1_4,
                        XmlNamespaceDmn15 => DmnVersionEnum.V1_5,
                        XmlNamespaceDmn16 => DmnVersionEnum.V1_6,
                        XmlNamespaceDmn17 => DmnVersionEnum.V1_7,
                        _ => throw Logger.Fatal<DmnParserException>($"Unknown DMN namespace: {reader.NamespaceURI}")
                    };
                }
            }
            throw Logger.Fatal<DmnParserException>("Could not detect DMN version - no definitions element found");
        }

        /// <summary>
        /// Parse the <paramref name="filePath">file</paramref> with DMN Model XML definition, automatically detecting the DMN version from the root element namespace.
        /// </summary>
        /// <param name="filePath">Path to the file to be parsed</param>
        /// <returns>Parsed DMN Model</returns>
        /// <summary>
        /// When true (default), DMN 1.3 files exported by Camunda Modeler are automatically
        /// parsed using <see cref="DmnVersionEnum.V1_3ext"/> rules, which use the output Name
        /// attribute (instead of Label) for variable naming — matching Camunda's conventions.
        /// </summary>
        public static bool AutoUpgradeCamundaExports { get; set; } = true;

        public static DmnModel ParseAutoDetect(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw Logger.Fatal<DmnParserException>($"{nameof(filePath)} is null or empty");
            if (!File.Exists(filePath)) throw Logger.Fatal<DmnParserException>($"File {filePath} doesn't exist");

            var content = File.ReadAllText(filePath);
            var version = DetectVersion(content);

            // Auto-upgrade V1_3 → V1_3ext for Camunda exports
            if (AutoUpgradeCamundaExports && version == DmnVersionEnum.V1_3 && IsCamundaExport(content))
            {
                version = DmnVersionEnum.V1_3ext;
                Logger.Info($"Auto-upgraded DMN version to V1_3ext (Camunda export detected) for file {filePath}");
            }
            else
            {
                Logger.Info($"Auto-detected DMN version {version} for file {filePath}");
            }

            var model = ParseString(content, version);
            model.SourcePath = filePath;
            return model;
        }

        /// <summary>
        /// Checks whether the DMN XML content was exported by Camunda Modeler
        /// by inspecting the exporter attribute on the root definitions element.
        /// </summary>
        private static bool IsCamundaExport(string xmlContent)
        {
            try
            {
                using var reader = XmlReader.Create(new StringReader(xmlContent));
                while (reader.Read())
                {
                    if (reader.NodeType == XmlNodeType.Element && reader.LocalName == DefinitionsElement)
                    {
                        var exporter = reader.GetAttribute("exporter");
                        return exporter != null &&
                               exporter.Contains("amunda", StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
            catch { /* best-effort detection */ }
            return false;
        }

        /// <summary>
        /// Parse the <paramref name="filePath">file</paramref> with DMN Model XML definition based on <paramref name="dmnVersion">DMN standard version</paramref>.
        /// </summary>
        /// <param name="filePath">Path to the file to be parsed</param>
        /// <param name="dmnVersion">DMN standard version to be used for parsing. Version 1.1 (<see cref="DmnVersionEnum.V1_1"/> is used as default if the version is not provided.</param>
        /// <returns> Parsed DMN Model</returns>
        /// <exception cref="DmnParserException">Missing file path (<paramref name="filePath"/> is null or empty)</exception>
        /// <exception cref="DmnParserException">File doesn't exist</exception>
        /// <exception cref="DmnParserException">Can't parse file</exception>
        public static DmnModel Parse(string filePath, DmnVersionEnum dmnVersion = DmnVersionEnum.V1_1)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw Logger.Fatal<DmnParserException>($"{nameof(filePath)} is null or empty");
            if (!File.Exists(filePath)) throw Logger.Fatal<DmnParserException>($"File {filePath} doesn't exist");
            ValidateUnsupportedFeatures(File.ReadAllText(filePath));

            DmnModel def;
            // ReSharper disable once AssignNullToNotNullAttribute
            using (var rdr = XmlReader.Create(new StreamReader(filePath), ReaderSettings))
            {
                try
                {
                    Logger.Info($"Parsing DMN file {filePath}...");

                    switch (dmnVersion)
                    {
                        case DmnVersionEnum.V1_1:
                            def = (DmnModel)DmnDefinitionsSerializer.Deserialize(rdr);
                            break;
                        case DmnVersionEnum.V1_3:
                        case DmnVersionEnum.V1_3ext:
                            def = (DmnModel)DmnDefinitionsSerializer13.Deserialize(rdr);
                            break;
                        case DmnVersionEnum.V1_4:
                            def = (DmnModel)DmnDefinitionsSerializer14.Deserialize(rdr);
                            break;
                        case DmnVersionEnum.V1_5:
                            def = (DmnModel)DmnDefinitionsSerializer15.Deserialize(rdr);
                            break;
                        case DmnVersionEnum.V1_6:
                            def = (DmnModel)DmnDefinitionsSerializer16.Deserialize(rdr);
                            break;
                        case DmnVersionEnum.V1_7:
                            def = (DmnModel)DmnDefinitionsSerializer17.Deserialize(rdr);
                            break;
                        default:
                            throw new ArgumentOutOfRangeException(nameof(dmnVersion), dmnVersion, null);
                    }

                    Logger.Info($"Parsed DMN file {filePath}");
                }
                catch (Exception ex)
                {
                    throw Logger.Fatal<DmnParserException>($"Can't parse file {filePath}: {ex.Message}", ex);
                }
            }

            def.DmnVersion=dmnVersion;
            ValidateDeclaredVersion(def);
            def.SourcePath = filePath;
            return def;
        }

        /// <summary>
        /// DMN 1.7 makes <c>definitions/@dmnVersion</c> required. Reject a missing or
        /// inconsistent declaration instead of silently accepting a mislabelled model.
        /// </summary>
        private static void ValidateDeclaredVersion(DmnModel model)
        {
            if (model.DmnVersion != DmnVersionEnum.V1_7) return;

            var declared = model.DeclaredVersion?.Trim();
            if (string.IsNullOrEmpty(declared))
                throw Logger.Fatal<DmnParserException>(
                    "DMN 1.7 requires a definitions/@dmnVersion attribute");

            var is17 = declared == "1.7"
                       || declared.StartsWith("1.7.", StringComparison.Ordinal)
                       || declared.StartsWith("1.7-", StringComparison.OrdinalIgnoreCase);
            if (!is17)
                throw Logger.Fatal<DmnParserException>(
                    $"DMN 1.7 document declares dmnVersion=\"{declared}\"; expected a 1.7 version");
        }

        /// <summary>
        /// Parse the <paramref name="dmnDefinition">string</paramref> with DMN Model XML definition based on <see cref="DmnVersionEnum.V1_3">DMN standard version 1.3</see>.
        /// </summary>
        /// <param name="dmnDefinition">DMN Model XML definition</param>
        /// <returns>Parsed DMN Model</returns>
        /// <exception cref="DmnParserException">Missing DMN Model definition (<paramref name="dmnDefinition"/> is null or empty)</exception>
        /// <exception cref="DmnParserException">Can't parse DMN definition</exception>
        public static DmnModel ParseString13(string dmnDefinition)
        {
            return ParseString(dmnDefinition, DmnVersionEnum.V1_3);
        }

        /// <summary>
        /// Parse the <paramref name="dmnDefinition">string</paramref> with DMN Model XML definition based on <see cref="DmnVersionEnum.V1_3">DMN standard version 1.3 with extensions</see>.
        /// </summary>
        /// <param name="dmnDefinition">DMN Model XML definition</param>
        /// <returns>Parsed DMN Model</returns>
        /// <exception cref="DmnParserException">Missing DMN Model definition (<paramref name="dmnDefinition"/> is null or empty)</exception>
        /// <exception cref="DmnParserException">Can't parse DMN definition</exception>
        // ReSharper disable once InconsistentNaming
        public static DmnModel ParseString13ext(string dmnDefinition)
        {
            return ParseString(dmnDefinition, DmnVersionEnum.V1_3ext);
        }

        /// <summary>
        /// Parse the <paramref name="dmnDefinition">string</paramref> with DMN Model XML definition based on <see cref="DmnVersionEnum.V1_4">DMN standard version 1.4</see>.
        /// </summary>
        /// <param name="dmnDefinition">DMN Model XML definition</param>
        /// <returns>Parsed DMN Model</returns>
        public static DmnModel ParseString14(string dmnDefinition)
        {
            return ParseString(dmnDefinition, DmnVersionEnum.V1_4);
        }

        /// <summary>
        /// Parse the <paramref name="dmnDefinition">string</paramref> with DMN Model XML definition based on <see cref="DmnVersionEnum.V1_5">DMN standard version 1.5</see>.
        /// </summary>
        /// <param name="dmnDefinition">DMN Model XML definition</param>
        /// <returns>Parsed DMN Model</returns>
        public static DmnModel ParseString15(string dmnDefinition)
        {
            return ParseString(dmnDefinition, DmnVersionEnum.V1_5);
        }
        /// <summary>
        /// Parse the <paramref name="dmnDefinition">string</paramref> with DMN Model XML definition based on <see cref="DmnVersionEnum.V1_6">DMN standard version 1.6</see>.
        /// </summary>
        /// <param name="dmnDefinition">DMN Model XML definition</param>
        /// <returns>Parsed DMN Model</returns>
        public static DmnModel ParseString16(string dmnDefinition)
        {
            return ParseString(dmnDefinition, DmnVersionEnum.V1_6);
        }

        /// <summary>
        /// Parse the <paramref name="dmnDefinition">string</paramref> with DMN Model XML definition based on <see cref="DmnVersionEnum.V1_7">DMN standard version 1.7</see>.
        /// DMN 1.7 is a preview: only the model structure is supported, not its new semantics.
        /// </summary>
        /// <param name="dmnDefinition">DMN Model XML definition</param>
        /// <returns>Parsed DMN Model</returns>
        /// <exception cref="DmnParserException">Missing DMN Model definition (<paramref name="dmnDefinition"/> is null or empty)</exception>
        /// <exception cref="DmnParserException">Can't parse DMN definition</exception>
        public static DmnModel ParseString17(string dmnDefinition)
        {
            return ParseString(dmnDefinition, DmnVersionEnum.V1_7);
        }

        /// <summary>
        /// Parse the <paramref name="dmnDefinition">string</paramref> with DMN Model XML definition based on <paramref name="dmnVersion">DMN standard version</paramref>.
        /// </summary>
        /// <param name="dmnDefinition">DMN Model XML definition</param>
        /// <param name="dmnVersion">DMN standard version to be used for parsing. Version 1.1 (<see cref="DmnVersionEnum.V1_1"/> is used as default if the version is not provided.</param>
        /// <returns>Parsed DMN Model</returns>
        /// <exception cref="DmnParserException">Missing DMN Model definition (<paramref name="dmnDefinition"/> is null or empty)</exception>
        /// <exception cref="DmnParserException">Can't parse DMN definition</exception>
        public static DmnModel ParseString(string dmnDefinition, DmnVersionEnum dmnVersion = DmnVersionEnum.V1_1)
        {
            dmnDefinition = dmnDefinition?.Trim();
            if (string.IsNullOrWhiteSpace(dmnDefinition)) throw Logger.Fatal<DmnParserException>("Missing DMN Model definition");
            ValidateUnsupportedFeatures(dmnDefinition);

            DmnModel def;
            // ReSharper disable once AssignNullToNotNullAttribute
            using (var rdr = XmlReader.Create(new StringReader(dmnDefinition), ReaderSettings))
            {
                try
                {
                    Logger.Info($"Parsing DMN definition from given string...");
                    if (Logger.IsTraceEnabled)
                        Logger.Trace(dmnDefinition);

                    switch (dmnVersion)
                    {
                        case DmnVersionEnum.V1_1:
                            def = (DmnModel)DmnDefinitionsSerializer.Deserialize(rdr);
                            break;
                        case DmnVersionEnum.V1_3:
                        case DmnVersionEnum.V1_3ext:
                            def = (DmnModel)DmnDefinitionsSerializer13.Deserialize(rdr);
                            break;
                        case DmnVersionEnum.V1_4:
                            def = (DmnModel)DmnDefinitionsSerializer14.Deserialize(rdr);
                            break;
                        case DmnVersionEnum.V1_5:
                            def = (DmnModel)DmnDefinitionsSerializer15.Deserialize(rdr);
                            break;
                        case DmnVersionEnum.V1_6:
                            def = (DmnModel)DmnDefinitionsSerializer16.Deserialize(rdr);
                            break;
                        case DmnVersionEnum.V1_7:
                            def = (DmnModel)DmnDefinitionsSerializer17.Deserialize(rdr);
                            break;
                        default:
                            throw new ArgumentOutOfRangeException(nameof(dmnVersion), dmnVersion, null);
                    }

                    Logger.Info($"Parsed DMN definition from given string");
                }
                catch (Exception ex)
                {
                    throw Logger.Fatal<DmnParserException>($"Can't parse definition from given string: {ex.Message}", ex);
                }
            }
            
            def.DmnVersion=dmnVersion;
            ValidateDeclaredVersion(def);
            return def;
        }
    }
}
