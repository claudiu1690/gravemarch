#if GM_DEBUG || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using TMPro;
using UnityEngine;

/// Debug hooks for the DEEDS page: the -deedsaudit runner (GMDeedsPageAudit) drives these.
internal sealed partial class GMDeedsScreen
{
    static System.Text.RegularExpressions.Regex Forbidden => GMTextAudit.Forbidden;

    internal Page AuditPage => page;
    internal Filter AuditFilter => filter;
    internal int AuditFocus => focus;
    internal RectTransform AuditScreen => screen;

    internal void AuditShow(Page next, Filter hero)
    {
        page = next;
        filter = hero;
        Rebuild(null);
    }

    /// Focuses the first cell whose key starts with this text (a setup card, a locked Feat). False when there is none.
    internal bool AuditFocusKey(string prefix)
    {
        int index = cells.FindIndex(c => c.key != null && c.key.StartsWith(prefix, System.StringComparison.Ordinal));
        if (index < 0) return false;
        Focus(index);
        return true;
    }

    /// The first Feat that is locked now (the Storm Feats until the Pale Regent falls), or null.
    internal static string AuditLockedFeat(Filter hero) => DeedsCatalogue.OfKind(DeedKind.Feat)
        .Where(d => hero == Filter.Both || d.Hero == "" || d.Hero == Hero(hero)).FirstOrDefault(FeatLocked)?.Id;

    /// Text checks in the 1920 x 1080 reference space: type size, fit, overlap, off-screen and forbidden words (GMTextAudit).
    internal int Audit(string state, List<string> report) => GMTextAudit.Check(screen, state, report, Forbidden);
}
#endif
