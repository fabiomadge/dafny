using System.Reflection;
using Microsoft.Dafny;

namespace DafnyDriver.Test;

public class CommandOptionRegistrationsTest {

  [Fact]
  public void EveryCommandRegistrationIsListed() {
    var declared = typeof(DafnyNewCli).Assembly.GetTypes()
      .SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic |
                                          BindingFlags.DeclaredOnly))
      .Where(method => method.Name == "RegisterOptions" && method.GetParameters().Length == 0)
      .Select(Describe);
    var listed = DafnyNewCli.CommandOptionRegistrations.Select(register => Describe(register.Method));

    Assert.Equal(declared.Order(), listed.Order());
  }

  private static string Describe(MethodInfo method) => $"{method.DeclaringType!.FullName}.{method.Name}";
}
