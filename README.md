# LINQPad Driver LPRun Unit/Integration Test Runner

[![Latest build](https://github.com/i2van/LPRun/workflows/build/badge.svg)](https://github.com/i2van/LPRun/actions)
[![NuGet](https://img.shields.io/nuget/v/LPRun)](https://www.nuget.org/packages/LPRun)
[![Downloads](https://img.shields.io/nuget/dt/LPRun)](https://www.nuget.org/packages/LPRun)
[![License](https://img.shields.io/badge/license-MIT-yellow)](https://opensource.org/licenses/MIT)

## Table of Contents

* [Description](#description)
* [.NET Versions Supported](#net-versions-supported)
* [Download](#download)
* [Usage](#usage)
  * [Setup](#setup)
  * [LINQPad Test Script Example](#linqpad-test-script-example)
  * [NUnit Test Example](#nunit-test-example)
* [Known Issues](#known-issues)
  * [Unit Testing Framework Support](#unit-testing-framework-support)
  * [macOS Support](#macos-support)
  * [LINQPad Runtime Reference](#linqpad-runtime-reference)
* [Authors](#authors)
* [Credits](#credits)
  * [Tools](#tools)
  * [NuGet](#nuget)
* [Licenses](#licenses)

## Description

LPRun is a unit/integration test runner for LINQPad drivers. It can be used for testing [LINQPad](https://www.linqpad.net) drivers,
e.g., [CsvLINQPadDriver for LINQPad](https://github.com/i2van/CsvLINQPadDriver), or for running LINQPad scripts.

## .NET Versions Supported

Scripts targeting `.NET 8` through `.NET 11` are supported. Use the following LINQPad script to check which .NET version is used by LPRun:

```csharp
<Query Kind="Expression"/>

System.Environment.Version
```

## Download

[![NuGet](https://img.shields.io/nuget/v/LPRun)](https://www.nuget.org/packages/LPRun)

## Usage

The driver under test **MUST NOT** be installed into LINQPad via NuGet. Otherwise, LPRun will use it instead of the local one.

### Setup

1. Create a test project.
2. Add the LPRun NuGet package [![NuGet](https://img.shields.io/nuget/v/LPRun)](https://www.nuget.org/packages/LPRun).
3. Create the following folder structure in the test project:

```text
LPRun # Created by the LPRun NuGet package.
    Templates # LINQPad script templates.
    Data      # Optional: driver data files.
```

4. Copy the LINQPad script templates and data files to the test build output folder by adding the following to the test project file:

```xml
<ItemGroup>
  <None Update="LPRun\Templates\**\*;LPRun\Data\**\*" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

### LINQPad Test Script Example

LPRun executes a LINQPad test script. The test script uses [AwesomeAssertions](https://github.com/AwesomeAssertions/AwesomeAssertions) for assertion checks.

[StringComparison.linq](https://github.com/i2van/CsvLINQPadDriver/blob/master/Tests/CsvLINQPadDriverTest/LPRun/Templates/StringComparison.linq) LINQPad test script example:

```csharp
var original = Books.First();
var copy = original with { Title = original.Title.ToUpper() };

var expectedEquality = original.Title.Equals(copy.Title, context.StringComparison);

original.Equals(copy).Should().Be(expectedEquality, Reason());

original.GetHashCode()
    .Equals(copy.GetHashCode())
    .Should()
    .Be(expectedEquality, Reason());
```

The `Reason()` method (which supplies the line number for assertion failure messages) and the `context` variable are injected by the [test](https://github.com/i2van/CsvLINQPadDriver/blob/master/Tests/CsvLINQPadDriverTest/LPRunTests.cs) [below](#nunit-test-example).

### NUnit Test Example

The full NUnit test code can be found [here](https://github.com/i2van/CsvLINQPadDriver/blob/master/Tests/CsvLINQPadDriverTest/LPRunTests.cs).

The example assumes the following layout:

- The test project references the driver project, so the driver files are copied to the test build output folder.
- The test build output folder is the driver build output folder with an additional `Tests` folder, e.g., the driver builds to `bin\$(Configuration)` and the test project sets `<OutputPath>..\..\bin\$(Configuration)\Tests</OutputPath>`. `InstallWithDepsJson` removes the `Tests` folder from the test build output folder path to find the driver dependencies JSON.

For other layouts, use the `InstallWithDepsJson` overload that accepts a function returning the driver build output folder path.

```csharp
[TestFixture]
public class LPRunTests
{
    [OneTimeSetUp]
    public void Init()
    {
        // Check that the driver is not installed via NuGet.
        Driver.EnsureNotInstalledViaNuGet("CsvLINQPadDriver");

        // Install the driver.
        Driver.InstallWithDepsJson(
            // The directory to copy driver files to.
            "CsvLINQPadDriver",
            // The LINQPad driver file name.
            "CsvLINQPadDriver.dll",
            // The test folder path.
            "Tests");
    }

    [Test]
    [TestCaseSource(nameof(TestsData))]
    public async Task Execute_ScriptWithDriverProperties_Success(
        (string linqScriptName,
         string? context,
         ICsvDataContextDriverProperties driverProperties) testData)
    {
        var (linqScriptName, context, driverProperties) = testData;

        // Arrange: Create the query connection header. Custom code can be added here.
        var queryConfig = GetQueryHeaders().Aggregate(
            new StringBuilder(),
            (stringBuilder, h) =>
        {
            stringBuilder.AppendLine(h);
            stringBuilder.AppendLine();
            return stringBuilder;
        }).ToString();

        // Arrange: Create a LINQPad test script.
        // You can also use the LinqScript.FromScript method.
        var linqScript = LinqScript.FromFile(
            $"{linqScriptName}.linq",
            queryConfig);

        // Act: Execute the LINQPad test script.
        var (output, error, exitCode) =
            await Runner.ExecuteAsync(linqScript);

        // Assert.
        error.Should().BeNullOrWhiteSpace();
        exitCode.Should().Be(0);

        // Helpers.
        IEnumerable<string> GetQueryHeaders()
        {
            // Connection header.
            yield return ConnectionHeader.Get(
                "CsvLINQPadDriver",
                "CsvLINQPadDriver.CsvDataContextDriver",
                driverProperties,
                "System.Runtime.CompilerServices");

            // AwesomeAssertions helper.
            yield return
                 "string Reason([CallerLineNumber] int sourceLineNumber = 0) =>" +
                @" $""something went wrong at line #{sourceLineNumber}"";";

            // Test context.
            if (!string.IsNullOrWhiteSpace(context))
            {
                yield return $"var context = {context};";
            }
        }
    }

    private static IEnumerable<
        (string linqScriptName,
         string? context,
         ICsvDataContextDriverProperties driverProperties)> TestsData()
    {
        // Omitted for brevity.
    }
}
```

Tests can also be run in parallel:

```csharp
[TestFixture]
public class LPRunTests
{
    [Test]
    [Parallelizable(ParallelScope.Children)]
    [TestCaseSource(nameof(ParallelizableTestsData))]
    public void Execute_ScriptWithDriverProperties_Success(
        (string linqScriptName,
         string? context,
         ICsvDataContextDriverProperties driverProperties,
         int index) testData)
    {
        // ...

        // Arrange: Create a LINQPad test script.
        // You can also use the LinqScript.FromScript method.
        var linqScript = LinqScript.FromFile(
            $"{linqScriptName}.linq",
            queryConfig,
            $"{linqScriptName}_{testData.index}");

        // ...
    }

    private static IEnumerable<
        (string linqScriptName,
         string? context,
         ICsvDataContextDriverProperties driverProperties,
         int index)> TestsData()
    {
        // Omitted for brevity.
    }

    // Parallelized test data.
    private static IEnumerable<
        (string linqScriptName,
         string? context,
         ICsvDataContextDriverProperties driverProperties,
         int index)> ParallelizableTestsData() =>
        TestsData().AugmentWithFileIndex(
            static testData => Path.GetFileName(testData.linqScriptName),
            static (testData, index) => { testData.index = index; return testData; });
}
```

## Known Issues

### Unit Testing Framework Support

LPRun is tested with [NUnit](https://github.com/nunit/nunit). Other test frameworks should work as well.

### macOS Support

Running LPRun on macOS is [not supported](https://github.com/i2van/LPRun/issues/1#issuecomment-3653679537) yet.

### LINQPad Runtime Reference

Avoid referencing `LINQPad.Runtime.dll` in your tests, e.g., for [Moq](https://github.com/moq/moq4):

```csharp
// Reference to IConnectionInfo from LINQPad.Runtime.dll:
var connectionInfoMock = new Mock<LINQPad.Extensibility.DataContext.IConnectionInfo>();
var driverProperties   = new DriverProperties(connectionInfoMock.Object);
```

This code compiles but fails at runtime with the `Could not load file or assembly LINQPad.Runtime` error. If you still need to reference it, add the following target, which copies the assembly to the output folder of the test project:

```xml
<Target Name="CopyLINQPadRuntimeToOutput" AfterTargets="Build">
  <Copy SourceFiles="$(OutputPath)\LPRun\Bin\LINQPad.Runtime.dll" DestinationFolder="$(OutputPath)" UseHardlinksIfPossible="true" />
</Target>
```

You can avoid referencing the `LINQPad.Runtime.dll` assembly by using mocking framework facilities. For example, with [Moq](https://github.com/moq/moq4) you can extract the `IDriverProperties` interface and set up driver properties as follows:

```csharp
var driverProperties = Mock.Of<IDriverProperties>(props =>
    props.BoolProp   == true     &&
    props.IntProp    == 42       &&
    props.StringProp == "string"
);
```

## Authors

* [Ivan Ivon](https://github.com/i2van)
* [LINQPad.Runtime](https://www.linqpad.net)/[LPRun](https://www.linqpad.net/lprun.aspx) binaries ([license](https://www.linqpad.net/eula.txt)) by [Joseph Albahari](https://www.albahari.com)

## Credits

### Tools

* [LINQPad](https://www.linqpad.net)
* [LINQPad Command-Line and Scripting](https://www.linqpad.net/lprun.aspx)

### NuGet

* [AwesomeAssertions](https://github.com/AwesomeAssertions/AwesomeAssertions)
* [Moq](https://github.com/moq/moq4)
* [NUnit](https://github.com/nunit/nunit)

## Licenses

* [LICENSE](https://github.com/i2van/LPRun/blob/main/LICENSE) ([MIT](https://opensource.org/licenses/MIT))
* [LINQPad End User License Agreement](https://www.linqpad.net/eula.txt)
