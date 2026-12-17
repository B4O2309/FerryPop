using System;
using UnityEditor;
using UnityEngine;

namespace FerryPop.Editor
{
    public static class DeckPathTests
    {
        static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("[DeckPath] " + detail);
        }

        [MenuItem("Ferry Pop/Tests/Deck paths")]
        public static void Run()
        {
            var start = new Vector2(130, 720);
            var corner = new Vector2(130, 520);
            var end = new Vector2(330, 520);
            var still = new DeckPath(new[] { start, start, start }, 40);
            Check(still.Length == 0 && still.Points.Count == 1, "Coincident waypoints");
            Check(still.Sample(4, out var up) == start && up == Vector2.down, "Stationary pose");
            var straight = new DeckPath(new[] { start, start, corner, corner }, 40);
            Check(straight.Length == 200 && straight.Points.Count == 2, "Duplicate removal");
            var sharp = new DeckPath(new[] { start, corner, end }, 0);
            Check(sharp.Length == 400 && sharp.Sample(200, out _) == corner, "Zero radius");

            var bend = new DeckPath(new[] { start, corner, end }, 40);
            Check(bend.Length > 384.7f && bend.Length < 385.1f, "Quarter bend length");
            Check(bend.Sample(-5, out var enter) == start && enter == Vector2.down, "Start clamp");
            Check(bend.Sample(500, out var leave) == end && leave == Vector2.right, "End clamp");
            var middle = bend.Sample(.5f * bend.Length, out var diagonal);
            Check(Vector2.Distance(middle, new Vector2(140, 530)) < .05f &&
                  Vector2.Dot(diagonal, new Vector2(1, -1).normalized) > .999f, "Corner apex");
            CheckMotion(bend);

            var shift = new DeckPath(new[] { start, corner, new Vector2(134, 520), new Vector2(134, 410) }, 44);
            Check(shift.Length >= 310 && shift.Length < 310.2f, "Tiny lateral offset");
            for (int i = 0; i <= 100; i++)
            {
                var p = shift.Sample(shift.Length * i / 100, out var direction);
                Check(p.x >= 129.99f && p.x <= 134.01f && direction.y < -.99f, "Near-aligned berth");
            }
            CheckMotion(shift);

            // Two consecutive bends share a short leg, followed by a long turn.
            var winding = new DeckPath(new[] { start, corner, new Vector2(230, 520),
                new Vector2(230, 420), new Vector2(510, 420), new Vector2(510, 300) }, 60);
            CheckMotion(winding);
            foreach (var p in winding.Points)
                Check(p.x >= 130 && p.x <= 510 && p.y >= 300 && p.y <= 720, "Board boundary");
            Debug.Log("[DeckPath] PASS bends, length, headings, endpoints and tight offsets.");
        }

        static void CheckMotion(DeckPath route)
        {
            var previous = route.Sample(0, out var heading);
            int count = Mathf.CeilToInt(route.Length);
            float step = route.Length / count;
            for (int i = 1; i <= count; i++)
            {
                var p = route.Sample(i * step, out var next);
                Check(Mathf.Abs(next.magnitude - 1) < .001f, "Unit tangent");
                Check(Vector2.Dot(heading, next) > .995f, "Heading continuity");
                Check(Mathf.Abs(Vector2.Distance(previous, p) - step) < .012f, "Uniform speed");
                previous = p;
                heading = next;
            }
            float length = 0;
            for (int i = 1; i < route.Points.Count; i++)
            {
                length += Vector2.Distance(route.Points[i - 1], route.Points[i]);
                Check(Vector2.Distance(route.Sample(length, out _), route.Points[i]) < .01f, "Preview matches motion");
            }
        }
    }
}
