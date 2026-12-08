#region Purpose
// A small valid model the conformance fixtures start from.
#endregion

#region Design
// Start:
// An actor `user`, a subject `app`, and use cases `a` and `b` in it, with `user` on both.
#endregion

using TimeWarp.Ramani.UseCases;

namespace TimeWarp.Ramani.UseCases.Tests;

internal static class SampleModel
{
  internal static UseCaseModelBuilder Start(string name = "sample") =>
    UseCaseModel.Named(name)
      .Actor("user")
      .Subject("app")
      .UseCase("a").In("app").ExtensionPoint("hook").Done()
      .UseCase("b").In("app").Done()
      .Associate("user", "a")
      .Associate("user", "b");
}
