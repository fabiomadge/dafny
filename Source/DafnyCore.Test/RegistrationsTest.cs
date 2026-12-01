using System.Reflection;
using Microsoft.Dafny;

namespace DafnyCore.Test;

public class RegistrationsTest {

  [Fact]
  public void EveryRegistrationMethodIsListed() {
    var declared = typeof(Registrations).Assembly.GetTypes()
      .SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic |
                                          BindingFlags.DeclaredOnly))
      .Where(method => method.Name is "RegisterOptions" or "RegisterErrors" && method.GetParameters().Length == 0)
      .Select(Describe);
    var listed = Registrations.All.Select(register => Describe(register.Method));

    Assert.Equal(declared.Order(), listed.Order());
  }

  private static string Describe(MethodInfo method) => $"{method.DeclaringType!.FullName}.{method.Name}";
}
