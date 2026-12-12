using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Security;
using System.Xml;

using static LPRun.LPRunException;

// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Global

namespace LPRun;

/// <summary>
/// Provides a method for getting the LINQPad script connection header.
/// </summary>
public static class ConnectionHeader
{
    private static readonly string[] DefaultNamespaces = [ "AwesomeAssertions" ];

    /// <summary>
    /// Gets the LINQPad script connection header.
    /// </summary>
    /// <typeparam name="T">The type of the driver configuration object.</typeparam>
    /// <param name="driverAssemblyName">The driver assembly name.</param>
    /// <param name="driverNamespace">The fully qualified name of the driver type.</param>
    /// <param name="driverConfig">The driver configuration object.</param>
    /// <param name="additionalNamespaces">The optional additional namespaces.</param>
    /// <returns>The LINQPad connection header in XML format.</returns>
    /// <exception cref="LPRunException">Keeps the original exception as <see cref="P:System.Exception.InnerException"/>.</exception>
    /// <example>
    /// This shows how to get the LINQPad script connection header:
    /// <code>
    /// var connectionHeader = ConnectionHeader.Get(
    ///     // The driver assembly name.
    ///     "CsvLINQPadDriver",
    ///     // The fully qualified name of the driver type.
    ///     "CsvLINQPadDriver.CsvDataContextDriver",
    ///     // The driver configuration object.
    ///     driverProperties,
    ///     // The optional additional namespaces.
    ///     "System.Globalization",
    ///     "System.Runtime.CompilerServices"
    /// );
    /// </code>
    /// </example>
    public static string Get<T>(string driverAssemblyName, string driverNamespace, T driverConfig, params string[] additionalNamespaces)
        where T : notnull =>
        Wrap(() =>
            $@"<Query Kind=""Statements"">
  <Connection>
    <Driver Assembly=""{Escape(driverAssemblyName)}"">{Escape(driverNamespace)}</Driver>
    <DriverData>
{string.Join(Environment.NewLine, GetKeyValues(driverConfig).Select(static keyValuePair => $"      <{keyValuePair.Key}>{Escape(keyValuePair.Value)}</{keyValuePair.Key}>"))}
    </DriverData>
  </Connection>
  <NuGetReference>AwesomeAssertions</NuGetReference>
{string.Join(Environment.NewLine, DefaultNamespaces.Concat(additionalNamespaces).Select(static additionalNamespace => $"  <Namespace>{Escape(additionalNamespace)}</Namespace>"))}
</Query>");

    // Carriage returns are encoded as character references because XML parsers normalize CRLF to LF.
    private static string Escape(string value) =>
        SecurityElement.Escape(XmlConvert.VerifyXmlChars(value))!.Replace("\r", "&#xD;");

    private static IEnumerable<(string Key, string Value)> GetKeyValues<T>(T driverConfig)
        where T : notnull
    {
        return driverConfig.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(static propertyInfo => propertyInfo is { CanRead: true, CanWrite: true } && propertyInfo.GetIndexParameters().Length == 0)
            .Select(propertyInfo => (XmlConvert.VerifyNCName(propertyInfo.Name), ValueToString(propertyInfo)));

        string ValueToString(PropertyInfo propertyInfo) =>
            propertyInfo.GetValue(driverConfig) switch
            {
                null           => string.Empty,
                bool v         => v ? "true" : "false",
                IConvertible v => v.ToString(CultureInfo.InvariantCulture),
                _              => throw new NotSupportedException($"Could not convert {propertyInfo.Name} of type {propertyInfo.PropertyType} to a string.")
            };
    }
}
