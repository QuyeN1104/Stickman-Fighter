using System;
using StickFighter;

// This executable checks pure C# rules without loading Unity or entering Play Mode.
internal static class OfflineRulesCheck
{
    private static int assertions;

    private static void Require(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new InvalidOperationException(message);
    }

    private static int Main()
    {
        var contacts = new AttackContacts();
        Require(!contacts.Resolve(1, true, true, false, true, 1, 2), "Inactive attacks must not hit.");
        Require(!contacts.Resolve(1, true, true, true, false, 1, 2), "Wrong limbs must not hit.");
        Require(!contacts.Resolve(1, false, true, true, true, 1, 2), "KO attackers must not hit.");
        Require(!contacts.Resolve(1, true, false, true, true, 1, 2), "KO targets must not take damage.");
        Require(!contacts.Resolve(1, true, true, true, true, 2.01f, 2), "Out-of-range contacts must not hit.");
        Require(!contacts.Resolve(1, true, true, true, true, float.NaN, 2), "Non-finite distance must not hit.");
        Require(!contacts.Resolve(1, true, true, true, true, 1, float.PositiveInfinity), "Non-finite range must not hit.");
        Require(contacts.Resolve(1, true, true, true, true, 2, 2), "Boundary contact must hit.");
        Require(!contacts.Resolve(1, true, true, true, true, 1, 2), "Repeated contacts must deduplicate.");
        Require(contacts.Resolve(2, true, true, true, true, 1, 2), "Each target has independent deduplication.");
        contacts.Reset();
        Require(contacts.Resolve(1, true, true, true, true, 1, 2), "A new attack must clear prior contacts.");
        Console.WriteLine("Passed " + assertions + " pure C# contact-rule assertions. No Unity execution.");
        return 0;
    }
}
