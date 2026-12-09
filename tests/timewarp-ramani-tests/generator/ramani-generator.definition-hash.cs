#region Purpose
// Generator tests for the emitted DefinitionHash: its form, what changes it, and what does not.
#endregion
#region Design
// Each test runs the generator on two variants of one small chain and compares the emitted
// constants. See machine-definition-hash.cs for what the hash covers.
//
// Hash_Should_ChangeWhenAGuardBodyChanges:
// Example.md assumed lambda bodies are invisible to the hash; the generator reads them, so a
// changed guard body is a changed definition.
//
// Regions:
// A region's name and the region a state sits in are part of the definition.
#endregion

using System.Text.RegularExpressions;

namespace RamaniGeneratorTests;

[TestTag("Generator")]
public class DefinitionHash_Given_
{
  [ModuleInitializer]
  internal static void Register() => RegisterTests<DefinitionHash_Given_>();

  private static string Source(string offRow, string onEntry = "static lamp => lamp.Count++") => $$"""
    using TimeWarp.Ramani;

    public enum Power { Off, On }
    public sealed record Toggle(bool Allowed) : ISignal;
    public sealed class Lamp { public int Count { get; set; } }

    public sealed partial class PowerMachine
    {
      public static StateMachineDefinition Definition() =>
        Machine.Named<Power, Lamp>("power")
          .Initial(Power.Off)
          .State(Power.Off)
            {{offRow}}
            .Done()
          .State(Power.On)
            .Entry({{onEntry}})
            .On<Toggle>().GoTo(Power.Off).Done()
            .Done()
          .Build();
    }
    """;

  private const string GuardedRow = ".On<Toggle>().When(static (_, t) => t.Allowed).GoTo(Power.On).Done()";

  private static string HashOf(string source)
  {
    RamaniGeneratorRun ramaniGeneratorRun = RamaniGeneratorDriver.Run(source);
    ramaniGeneratorRun.Exception.ShouldBeNull();
    ramaniGeneratorRun.Errors.ShouldBeEmpty();
    string text = ramaniGeneratorRun.GeneratedSources.Single().SourceText.ToString();
    Match match = Regex.Match(text, "public const string DefinitionHash = \"([^\"]*)\";");
    match.Success.ShouldBeTrue();
    return match.Groups[1].Value;
  }

  public static async Task Hash_Should_BeLowercaseHexSha256()
  {
    HashOf(Source(GuardedRow)).ShouldMatch("^[0-9a-f]{64}$");
    await Task.CompletedTask;
  }

  public static async Task Hash_Should_IgnoreWhitespaceAndCommentsInABehavior()
  {
    string spaced = ".On<Toggle>().When(static (_, t) =>   /* proof */ t\n      .Allowed).GoTo(Power.On).Done()";

    HashOf(Source(spaced)).ShouldBe(HashOf(Source(GuardedRow)));
    await Task.CompletedTask;
  }

  public static async Task Hash_Should_ChangeWhenAGuardBodyChanges()
  {
    string changed = ".On<Toggle>().When(static (_, t) => !t.Allowed).GoTo(Power.On).Done()";

    HashOf(Source(changed)).ShouldNotBe(HashOf(Source(GuardedRow)));
    await Task.CompletedTask;
  }

  public static async Task Hash_Should_ChangeWhenAGuardIsRemoved()
  {
    string unguarded = ".On<Toggle>().GoTo(Power.On).Done()";

    HashOf(Source(unguarded)).ShouldNotBe(HashOf(Source(GuardedRow)));
    await Task.CompletedTask;
  }

  public static async Task Hash_Should_ChangeWhenAnEntryBehaviorChanges()
  {
    HashOf(Source(GuardedRow, "static lamp => lamp.Count--")).ShouldNotBe(HashOf(Source(GuardedRow)));
    await Task.CompletedTask;
  }

  public static async Task Hash_Should_ChangeWhenATransitionBecomesInternal()
  {
    string internalRow = ".On<Toggle>().When(static (_, t) => t.Allowed).Internal().Done()";
    HashOf(Source(internalRow)).ShouldNotBe(HashOf(Source(GuardedRow)));
    await Task.CompletedTask;
  }

  private static string Regions(string first, string second) => $$"""
    using TimeWarp.Ramani;

    public enum Power { Top, A, B }
    public sealed record Toggle(bool Allowed) : ISignal;
    public sealed class Lamp { public int Count { get; set; } }

    public sealed partial class PowerMachine
    {
      public static StateMachineDefinition Definition() =>
        Machine.Named<Power, Lamp>("power")
          .Initial(Power.Top)
          .State(Power.Top, t => t
            .Region("{{first}}", r => r.Initial(Power.A).State(Power.A, s => s.On<Toggle>().Internal().Done()))
            .Region("{{second}}", r => r.Initial(Power.B).State(Power.B, s => s.On<Toggle>().Internal().Done())))
          .Build();
    }
    """;

  public static async Task Hash_Should_ChangeWhenARegionIsRenamed()
  {
    HashOf(Regions("left", "right")).ShouldNotBe(HashOf(Regions("left", "other")));
    HashOf(Regions("left", "right")).ShouldBe(HashOf(Regions("left", "right")));
    await Task.CompletedTask;
  }
}
