using System;
using System.Collections.Generic;

namespace Gravemarch.Core
{
    internal sealed class RunePouch
    {
        [Serializable]
        internal sealed class Stack
        {
            public string id;
            public int count;
        }

        // Counts include socketed stones. The displayed pouch subtracts the two reservations.
        readonly Dictionary<DomainRune, int> owned = new();
        readonly DomainRune[] sockets = new DomainRune[RuneBook.SocketCount];
        readonly HashSet<string> lordClaims = new(StringComparer.OrdinalIgnoreCase);

        readonly HashSet<DomainRune> unseen = new();

        internal bool HasUnseen
        {
            get
            {
                foreach (var rune in unseen) if (Available(rune) > 0) return true;
                return false;
            }
        }

        internal bool IsUnseen(DomainRune rune) => unseen.Contains(rune);
        internal bool See(DomainRune rune) => unseen.Remove(rune);
        internal List<string> SaveUnseen()
        {
            var ids = new List<string>();
            foreach (var rune in RuneBook.Catalog) if (unseen.Contains(rune)) ids.Add(rune.Id);
            return ids;
        }

        internal bool Swap()
        {
            if (sockets[0] == null || sockets[1] == null) return false;
            (sockets[0], sockets[1]) = (sockets[1], sockets[0]);
            return true;
        }

        internal bool ClaimLord(string id, int tier) => lordClaims.Add($"{tier}:{id}");

        internal void Grant(DomainRune rune)
        {
            owned.TryGetValue(rune, out int count);
            if (count == int.MaxValue) return;
            owned[rune] = count + 1;
            unseen.Add(rune);
        }

        internal int Available(DomainRune rune)
        {
            if (rune == null || !owned.TryGetValue(rune, out int count)) return 0;
            foreach (var socketed in sockets)
                if (socketed == rune) count--;
            return count;
        }

        internal DomainRune Socketed(int index) => ValidIndex(index) ? sockets[index] : null;
        bool ValidIndex(int index) => index >= 0 && index < sockets.Length;

        internal bool Socket(DomainRune rune, int index)
        {
            if (!ValidIndex(index) || sockets[index] == rune || Available(rune) <= 0) return false;
            sockets[index] = rune;
            return true;
        }

        internal bool Unsocket(int index)
        {
            if (Socketed(index) == null) return false;
            sockets[index] = null;
            return true;
        }

        internal int Points(Domain domain)
        {
            int remaining = RuneBook.PointCap;
            int total = 0;
            foreach (var rune in sockets)
            {
                if (rune == null) continue;
                int value = Math.Min(remaining, rune.Points);
                if (rune.Domain == domain) total += value;
                remaining -= value;
            }
            return total;
        }

        internal List<Stack> SavePouch()
        {
            var result = new List<Stack>();
            foreach (var rune in RuneBook.Catalog)
                if (owned.TryGetValue(rune, out int count))
                    result.Add(new Stack { id = rune.Id, count = count });
            return result;
        }

        internal string[] SaveSockets() => Array.ConvertAll(sockets, rune => rune?.Id ?? "");
        internal List<string> SaveLordClaims()
        {
            var result = new List<string>(lordClaims);
            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        internal void Restore(List<Stack> pouch, string[] slotted, List<string> claims, List<string> unread = null)
        {
            owned.Clear();
            Array.Clear(sockets, 0, sockets.Length);
            lordClaims.Clear();
            unseen.Clear();
            if (pouch != null)
                foreach (var stack in pouch)
                {
                    if (stack == null || stack.count <= 0) continue;
                    var rune = RuneBook.Find(stack.id);
                    if (rune != null) owned[rune] = stack.count;
                }
            if (slotted != null)
                for (int i = 0; i < Math.Min(sockets.Length, slotted.Length); i++)
                    Socket(RuneBook.Find(slotted[i]), i);
            if (unread != null)
                foreach (var id in unread)
                {
                    var rune = RuneBook.Find(id);
                    if (rune != null && owned.ContainsKey(rune)) unseen.Add(rune);
                }
            if (claims != null)
                foreach (var claim in claims)
                    if (!string.IsNullOrWhiteSpace(claim)) lordClaims.Add(claim);
        }
    }
}
