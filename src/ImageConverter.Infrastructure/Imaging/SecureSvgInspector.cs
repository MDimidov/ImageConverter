using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using ImageConverter.Core.Models;

namespace ImageConverter.Infrastructure.Imaging;

public sealed class SecureSvgInspector
{
    private static readonly Regex LengthRegex = new(@"^\s*(?<value>[0-9]+(?:\.[0-9]+)?)", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public SvgDocumentDimensions Inspect(string path, SvgSecurityPolicy policy, CancellationToken cancellationToken)
    {
        policy = policy.Sanitize();
        var info = new FileInfo(path);
        if (!info.Exists || info.Length > policy.MaximumInputBytes)
        {
            throw new SvgSecurityException("svg_input_too_large", "SVG input is larger than the configured safety limit.");
        }

        var xml = File.ReadAllText(path, Encoding.UTF8);
        cancellationToken.ThrowIfCancellationRequested();
        RejectUnsafeText(xml);

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersFromEntities = 0,
            MaxCharactersInDocument = policy.MaximumInputBytes
        };

        try
        {
            using var stringReader = new StringReader(xml);
            using var reader = XmlReader.Create(stringReader, settings);
            var document = XDocument.Load(reader, LoadOptions.None);
            var root = document.Root;
            if (root is null || !string.Equals(root.Name.LocalName, "svg", StringComparison.OrdinalIgnoreCase))
            {
                throw new SvgSecurityException("malformed_svg", "SVG root element is missing.");
            }

            RejectUnsafeElements(root);
            var width = ParseLength(root.Attribute("width")?.Value);
            var height = ParseLength(root.Attribute("height")?.Value);
            var viewBox = ParseViewBox(root.Attribute("viewBox")?.Value);
            return new SvgDocumentDimensions(width, height, viewBox.Width, viewBox.Height);
        }
        catch (SvgSecurityException)
        {
            throw;
        }
        catch (XmlException exception)
        {
            throw new SvgSecurityException("malformed_svg", $"Malformed SVG: {exception.Message}");
        }
    }

    private static void RejectUnsafeText(string xml)
    {
        if (xml.Contains("<!DOCTYPE", StringComparison.OrdinalIgnoreCase) || xml.Contains("<!ENTITY", StringComparison.OrdinalIgnoreCase))
        {
            throw new SvgSecurityException("svg_external_entity_blocked", "SVG DTD or entity declarations are blocked.");
        }
    }

    private static void RejectUnsafeElements(XElement root)
    {
        foreach (var element in root.DescendantsAndSelf())
        {
            if (string.Equals(element.Name.LocalName, "script", StringComparison.OrdinalIgnoreCase))
            {
                throw new SvgSecurityException("svg_script_blocked", "SVG script content is blocked.");
            }

            foreach (var attribute in element.Attributes())
            {
                if (attribute.IsNamespaceDeclaration)
                {
                    continue;
                }

                var value = attribute.Value.Trim();
                if (attribute.Name.LocalName.StartsWith("on", StringComparison.OrdinalIgnoreCase))
                {
                    throw new SvgSecurityException("svg_event_handler_blocked", "SVG event-handler attributes are blocked.");
                }

                if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                    value.StartsWith("file://", StringComparison.OrdinalIgnoreCase) ||
                    value.Contains("url(http://", StringComparison.OrdinalIgnoreCase) ||
                    value.Contains("url(https://", StringComparison.OrdinalIgnoreCase) ||
                    value.Contains("url(file://", StringComparison.OrdinalIgnoreCase))
                {
                    throw new SvgSecurityException("svg_external_resource_blocked", "SVG external resource references are blocked.");
                }

                if (string.Equals(attribute.Name.LocalName, "href", StringComparison.OrdinalIgnoreCase) &&
                    !value.StartsWith("#", StringComparison.Ordinal) &&
                    !value.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                {
                    throw new SvgSecurityException("svg_external_resource_blocked", "SVG external resource references are blocked.");
                }
            }
        }
    }

    private static double? ParseLength(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Contains('%', StringComparison.Ordinal))
        {
            return null;
        }

        var match = LengthRegex.Match(value);
        return match.Success && double.TryParse(match.Groups["value"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    private static (double? Width, double? Height) ParseViewBox(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return (null, null);
        }

        var parts = value.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 4 ||
            !double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var width) ||
            !double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var height))
        {
            return (null, null);
        }

        return (width, height);
    }
}
