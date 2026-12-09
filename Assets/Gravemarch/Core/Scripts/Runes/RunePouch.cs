using System;
using System.Collections.Generic;

namespace Gravemarch.Core
{
    internal sealed class RunePouch
    {
        readonly HashSet<DomainRune> owned = new();
        readonly DomainRune[] sockets = new DomainRune[RuneBook.SocketCount];

        internal bool Owns(DomainRune rune) => rune != null && owned.Contains(rune);
        internal bool Grant(DomainRune rune) => rune != null && owned.Add(rune);
        internal bool Has(DomainRune rune) => rune != null && Array.IndexOf(sockets, rune) >= 0;
        internal bool Has(string id) => id != null &&
            (string.Equals(sockets[0]?.Id, id, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(sockets[1]?.Id, id, StringComparison.OrdinalIgnoreCase));
        internal bool Available(DomainRune rune) => Owns(rune) && !Has(rune);

        internal DomainRune Socketed(int index) => index >= 0 && index < sockets.Length ? sockets[index] : null;
        internal bool Socket(DomainRune rune, int index) => index >= 0 && Place(rune, index);

        internal bool Place(DomainRune rune, int index)
        {
            if (!Owns(rune) || index < -1 || index >= sockets.Length) return false;
            int previous = Array.IndexOf(sockets, rune);
            if (previous == index) return false;
            if (previous >= 0) sockets[previous] = null;
            if (index >= 0) sockets[index] = rune;
            return true;
        }

        internal bool Unsocket(int index) => Place(Socketed(index), -1);

        internal List<string> SaveOwned()
        {
            var result = new List<string>();
            foreach (var rune in RuneBook.All)
                if (Owns(rune)) result.Add(rune.Id);
            return result;
        }

        internal string[] SaveSockets() => Array.ConvertAll(sockets, rune => rune?.Id ?? "");

        internal void Restore(List<string> ids, string[] slotted)
        {
            owned.Clear();
            Array.Clear(sockets, 0, sockets.Length);
            if (ids != null)
                foreach (var id in ids) Grant(RuneBook.Find(id));
            if (slotted != null)
                for (int i = 0; i < Math.Min(sockets.Length, slotted.Length); i++)
                {
                    var rune = RuneBook.Find(slotted[i]);
                    if (Available(rune)) Socket(rune, i);
                }
        }
    }
}
