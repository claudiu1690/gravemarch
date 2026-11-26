using System;

// Existing scene anchors and saved rewards use the original serialized Domain enum values.
public static class ProvinceDomains
{
    public static (Domain main, Domain second) Migrate(string id, Domain main, Domain second)
    {
        if (main == Domain.Ash) main = Domain.Blood;
        if (second == Domain.Ash) second = Domain.Blood;
        if (main != Domain.Iron && second != Domain.Iron) return (main, second);
        return id switch
        {
            "gallowgate" => (Domain.Bone, Domain.Frost),
            "redwater" => (Domain.Blood, Domain.Bone),
            "emberford" => (Domain.Blood, Domain.Frost),
            "scorchmoor" => (Domain.Blood, Domain.Hex),
            "sanguine_stair" => (Domain.Blood, Domain.Bone),
            "vesper_abbey" => (Domain.Hex, Domain.Blood),
            "cinder_seat" => (Domain.Blood, Domain.Frost),
            "brandholt" or "ironmaw" or "cinderwick" => (Domain.Frost, Domain.Blood),
            _ => (main == Domain.Iron ? Domain.Frost : main,
                  second == Domain.Iron ? (main == Domain.Bone ? Domain.Hex : Domain.Bone) : second)
        };
    }

    public static int Hash(string id)
    {
        unchecked { int h = 23; foreach (char c in id) h = h * 31 + c; return h; }
    }

    public static (Domain main, Domain second, int a, int b) Roll(string id, Domain main, Domain second,
        bool fixedSecond, string kind, Random rng)
    {
        (main, second) = Migrate(id, main, second);
        if (!fixedSecond || main == second)
        {
            var cycle = Gravemarch.Core.BuildData.Domains;
            int index = rng.Next(cycle.Length);
            second = cycle[index];
            if (second == main) second = cycle[(index + 1) % cycle.Length];
        }
        var (a, b) = Amounts(kind, rng);
        return (main, second, a, b);
    }

    static (int main, int second) Amounts(string kind, Random rng) => kind switch
    {
        "Home" => (0, 0),
        "Boss" => (3, 2),
        "Lord" => (2, 1),
        _ => (2, rng.Next(2))
    };
}
