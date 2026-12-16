using UnityEngine;

using Gravemarch.Core;
using static GMMenuStyle;

// UI redesign (2026-12-09): keep the details and location label clear of the actual projected choices.
internal sealed partial class GMMarchMap
{
    static readonly Rect SafePage = new(16, 16, 1888, 1048);
    // UI fix 2 (2026-12-09)
    static readonly Rect FocusSocket = new(-38, -38, 76, 76), SpoilBadge = new(23, 5, 38, 38);

    void PlaceRouteOverlays()
    {
        routeObstacles.Clear();
        routeObstacles.Add(MarchHeader);
        routeObstacles.Add(RoutePrompt);
        if (marchBonuses) routeObstacles.Add(Bounds((RectTransform)marchBonuses.transform));
        foreach (var choice in choices)
        {
            // review R3 (2026-12-09): unavailable sockets have no route overlay.
            if (choice == null) continue;
            if (land && GM.I.cam) choice.point = ToPage(land.spots[choice.index].socket);
            Place(choice.node, choice.point);
            routeObstacles.Add(At(FocusSocket, choice.point));
            routeObstacles.Add(At(SpoilBadge, choice.point));
        }
        if (locationMark) routeObstacles.Add(Bounds(locationMark));
        foreach (var (mark, _, won) in pinned)
            if (won) routeObstacles.Add(Bounds(mark));
        foreach (var choice in choices)
            if (choice != null) PlaceNameTag(choice);

        if (locationPlate)
        {
            Rect mark = Bounds(locationMark);
            Vector2 size = locationPlate.rect.size;
            Rect label = new(mark.center.x - size.x / 2, mark.yMax + 7, size.x, size.y);
            // At the camp, the mark sits near the bottom edge.
            if (Fits(label) || TrySide(mark, size, Vector2.right, mark.center.y, 7, out label) ||
                TrySide(mark, size, Vector2.left, mark.center.y, 7, out label) ||
                TrySide(mark, size, Vector2.down, mark.center.x, 7, out label) ||
                TryFreeSpace(size, mark.center, out label))
            {
                Place(locationPlate, label.position);
                routeObstacles.Add(label);
            }
        }

        if (detailIndex < 0 || Time.unscaledTime < detailAt) return;
        var selected = choices[detailIndex];
        if (GameState.Flow != FlowState.MarchRoute || !TryDetailPosition(selected, out var card, out var side))
        {
            selected.detail.gameObject.SetActive(false);
            detailTick.enabled = false;
            return;
        }

        float appear = Mathf.Clamp01((Time.unscaledTime - detailAt) / CardReveal);
        Vector2 slide = -side * (8 * (1 - appear));
        if (!Fits(At(card, slide))) slide = Vector2.zero;
        Place(selected.detail, card.position + slide);
        selected.detailFade.alpha = appear;
        selected.detail.gameObject.SetActive(true);
        PlaceDetailTick(selected.point, At(card, slide), side, appear);
    }

    void PlaceNameTag(Choice choice)
    {
        Vector2 size = choice.tag.rect.size;
        float left = Mathf.Clamp(choice.point.x - size.x / 2, 0, 1920 - size.x);
        float top = Mathf.Min(choice.point.y + 50, 1080 - size.y);
        var tag = new Rect(left, top, size.x, size.y);
        if (!ClearsObstacles(tag))
        {
            // Some territory names reach the adjacent won mark. Keep the tag on its row and slide it just clear.
            float best = float.PositiveInfinity;
            foreach (var blocked in routeObstacles)
            {
                Consider(blocked.xMin - size.x - 2);
                Consider(blocked.xMax + 2);
            }

            void Consider(float x)
            {
                var test = new Rect(x, top, size.x, size.y);
                float distance = Mathf.Abs(x - left);
                if (x < 0 || test.xMax > 1920 || distance >= best || !ClearsObstacles(test)) return;
                tag = test;
                best = distance;
            }
        }
        Place(choice.tag, tag.position - choice.point);
        routeObstacles.Add(tag);
    }

    bool TryDetailPosition(Choice choice, out Rect card, out Vector2 side)
    {
        Vector2 point = choice.point, size = choice.detail.rect.size;
        var socket = At(FocusSocket, point);
        var tag = Bounds(choice.tag);
        var bounds = Rect.MinMaxRect(Mathf.Min(point.x - 54, tag.xMin), socket.yMin,
            Mathf.Max(point.x + 61, tag.xMax), tag.yMax);
        foreach (var direction in CardSides)
        {
            float align = direction.x != 0 ? point.y + 44 : point.x;
            if (TrySide(socket, size, direction, align, 40, out card) ||
                TrySide(bounds, size, direction, align, 40, out card))
            {
                side = direction;
                return true;
            }
        }
        side = Vector2.zero;
        return TryFreeSpace(size, point, out card);
    }

    bool TrySide(Rect anchor, Vector2 size, Vector2 side, float align, float gap, out Rect result)
    {
        bool horizontal = side.x != 0;
        float start = horizontal ? SafePage.yMin : SafePage.xMin;
        float span = horizontal ? size.y : size.x;
        float end = (horizontal ? SafePage.yMax : SafePage.xMax) - span;
        float target = Mathf.Clamp(align - span / 2, start, end);
        float fixedEdge = horizontal
            ? side.x > 0 ? anchor.xMax + gap : anchor.xMin - gap - size.x
            : side.y > 0 ? anchor.yMax + gap : anchor.yMin - gap - size.y;
        Rect best = default;
        float distance = float.PositiveInfinity;
        Consider(target);
        // For each rectangle, the nearest legal cross-axis coordinate is at one of its edges.
        foreach (var blocked in routeObstacles)
        {
            Consider((horizontal ? blocked.yMin : blocked.xMin) - span - 2);
            Consider((horizontal ? blocked.yMax : blocked.xMax) + 2);
        }
        result = best;
        return distance < float.PositiveInfinity;

        void Consider(float offset)
        {
            if (offset < start || offset > end || Mathf.Abs(offset - target) >= distance) return;
            Rect candidate = horizontal ? new Rect(fixedEdge, offset, size.x, size.y) : new Rect(offset, fixedEdge, size.x, size.y);
            if (!Fits(candidate)) return;
            best = candidate;
            distance = Mathf.Abs(offset - target);
        }
    }

    bool TryFreeSpace(Vector2 size, Vector2 point, out Rect result)
    {
        // The four adjacent placements normally suffice. An aspect-ratio edge case can still use open map space.
        Rect best = default;
        float distance = float.PositiveInfinity;
        for (int x = -1; x < routeObstacles.Count; x++)
        for (int y = -1; y < routeObstacles.Count; y++)
        {
            var candidate = new Rect(x < 0 ? SafePage.xMin : routeObstacles[x].xMax + 2,
                y < 0 ? SafePage.yMin : routeObstacles[y].yMax + 2, size.x, size.y);
            float offset = (candidate.center - point).sqrMagnitude;
            if (offset >= distance || !Fits(candidate)) continue;
            best = candidate;
            distance = offset;
        }
        result = best;
        return distance < float.PositiveInfinity;
    }

    bool Fits(Rect rect)
    {
        if (rect.xMin < SafePage.xMin || rect.xMax > SafePage.xMax || rect.yMin < SafePage.yMin || rect.yMax > SafePage.yMax)
            return false;
        return ClearsObstacles(rect);
    }

    bool ClearsObstacles(Rect rect)
    {
        foreach (var blocked in routeObstacles)
            if (rect.Overlaps(blocked)) return false;
        return true;
    }

    void PlaceDetailTick(Vector2 point, Rect card, Vector2 side, float alpha)
    {
        detailTick.enabled = false;
        if (side == Vector2.zero) return;
        bool horizontal = side.x != 0;
        float across = horizontal ? point.y : point.x;
        float crossMin = horizontal ? card.yMin : card.xMin;
        float crossMax = horizontal ? card.yMax : card.xMax;
        if (across < crossMin + 8 || across > crossMax - 8) return;
        float edge = horizontal ? side.x > 0 ? card.xMin : card.xMax : side.y > 0 ? card.yMin : card.yMax;
        float start = edge - (horizontal ? side.x : side.y) * 40;
        Rect tick = horizontal ? new Rect(Mathf.Min(edge, start), across - 4, 40, 8)
            : new Rect(across - 4, Mathf.Min(edge, start), 8, 40);
        // Treat the connector as part of the overlay; it must also clear the protected markers.
        if (!Fits(tick)) return;
        detailTick.sprite = SpriteFor(horizontal ? RouteArt.HorizontalTick : RouteArt.VerticalTick);
        detailTick.enabled = detailTick.sprite;
        detailTick.color = WithAlpha(Gold, alpha);
        detailTick.rectTransform.sizeDelta = tick.size;
        Place(detailTick.rectTransform, tick.position);
    }

    Rect Bounds(RectTransform item)
    {
        Vector2 topLeft = page.InverseTransformPoint(item.TransformPoint(new Vector2(item.rect.xMin, item.rect.yMax)));
        return new Rect(topLeft.x + 960, 540 - topLeft.y, item.rect.width, item.rect.height);
    }

    static Rect At(Rect rect, Vector2 position) => new(rect.position + position, rect.size);
    static void Place(RectTransform item, Vector2 point) => item.anchoredPosition = new Vector2(point.x, -point.y);
}
