using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]
#endif

namespace FerryPop
{
    // Screen coordinates, positive y down. Build once for a move or a preview.
    internal sealed class DeckPath
    {
        const float Epsilon = .001f;
        const int SamplesPerBend = 12;
        readonly List<Vector2> points = new List<Vector2>();
        readonly List<float> distances = new List<float>();
        readonly List<(Vector2 start, Vector2 end)> tangents = new List<(Vector2, Vector2)>();

        public float Length => distances[distances.Count - 1];
        public IReadOnlyList<Vector2> Points => points;

        public DeckPath(Vector2[] waypoints, float radius)
        {
            if (waypoints == null) throw new ArgumentNullException(nameof(waypoints));
            if (waypoints.Length == 0) throw new ArgumentException("A route needs a start.", nameof(waypoints));

            var nodes = new List<Vector2>(waypoints.Length) { waypoints[0] };
            for (int i = 1; i < waypoints.Length; i++)
                if (Vector2.Distance(nodes[nodes.Count - 1], waypoints[i]) > Epsilon)
                    nodes.Add(waypoints[i]);
            points.Add(nodes[0]);
            distances.Add(0);

            for (int i = 1; i + 1 < nodes.Count; i++)
            {
                var corner = nodes[i];
                Vector2 incoming = corner - nodes[i - 1], outgoing = nodes[i + 1] - corner;
                var forward = incoming.normalized;
                var across = outgoing.normalized;
                if (radius <= Epsilon || Mathf.Abs(Vector2.Dot(forward, across)) > .9999f)
                {
                    Straight(corner);
                    continue;
                }

                // A berth almost aligned with the lane should only require a gentle
                // lateral shift. Join two quadratics with the same tangent at midpoint.
                float reach = Mathf.Min(radius, incoming.magnitude * .5f);
                float half = outgoing.magnitude * .5f;
                if (half < reach && i + 2 < nodes.Count)
                {
                    var next = nodes[i + 2] - nodes[i + 1];
                    float span = Mathf.Min(reach, next.magnitude * .5f);
                    if (half < span && Vector2.Dot(next.normalized, forward) > .9999f)
                    {
                        Vector2 start = corner - forward * span, end = nodes[i + 1] + forward * span;
                        float handle = (span + half) * .5f;
                        Straight(start);
                        Bend(start + forward * handle, corner + outgoing * .5f);
                        Bend(end - forward * handle, end);
                        i++;
                        continue;
                    }
                }

                // Consume at most half of either leg, keeping neighbouring bends
                // disjoint and each turn within the original corner cell.
                float trim = Mathf.Min(reach, half);
                Straight(corner - forward * trim);
                Bend(corner, corner + across * trim);
            }
            Straight(nodes[nodes.Count - 1]);
        }

        void Straight(Vector2 point)
        {
            var direction = (point - points[points.Count - 1]).normalized;
            Append(point, direction, direction);
        }

        void Bend(Vector2 control, Vector2 end)
        {
            var start = points[points.Count - 1];
            var previous = (control - start).normalized;
            for (int i = 1; i <= SamplesPerBend; i++)
            {
                float t = (float)i / SamplesPerBend;
                var a = Vector2.Lerp(start, control, t);
                var b = Vector2.Lerp(control, end, t);
                var direction = (b - a).normalized;
                Append(Vector2.Lerp(a, b, t), previous, direction);
                previous = direction;
            }
        }

        void Append(Vector2 point, Vector2 start, Vector2 end)
        {
            float length = Vector2.Distance(points[points.Count - 1], point);
            if (length <= Epsilon) return;
            distances.Add(Length + length);
            points.Add(point);
            tangents.Add((start, end));
        }

        // The atlas points along local +Y. Deck space is Y-down, Unity UI is Y-up.
        public static Quaternion RotationFor(Vector2 tangent) =>
            Quaternion.Euler(0, 0, Mathf.Atan2(-tangent.x, -tangent.y) * Mathf.Rad2Deg);

        // Test a disc against the untravelled polyline, including just the
        // remaining fraction of the current segment. Bends have 12 chords.
        public bool IntersectsTail(Vector2 center,float distance,Vector2 start,float radius)
        {
            float radius2=radius*radius;
            if ((center-start).sqrMagnitude<radius2) return true;
            int index=distances.BinarySearch(distance);
            for (int i=index<0 ? ~index : index+1;i<points.Count;i++)
            {
                var end=points[i];
                if (Mathf.Max(start.x,end.x)+radius>=center.x &&
                    Mathf.Min(start.x,end.x)-radius<=center.x &&
                    Mathf.Max(start.y,end.y)+radius>=center.y &&
                    Mathf.Min(start.y,end.y)-radius<=center.y)
                {
                    var axis=end-start;
                    float dot=Vector2.Dot(center-start,axis);
                    float t=Mathf.Clamp01(dot/Mathf.Max(.000001f,axis.sqrMagnitude));
                    if ((center-(start+axis*t)).sqrMagnitude<radius2) return true;
                }
                start=end;
            }
            return false;
        }

        public Quaternion RotationAt(float distance)
        {
            Sample(distance, out var tangent);
            return RotationFor(tangent);
        }

        // Sample by travelled distance, independent of frame rate and waypoint density.
        public Vector2 Sample(float distance, out Vector2 tangent)
        {
            if (points.Count == 1)
            {
                tangent = Vector2.down;
                return points[0];
            }
            distance = Mathf.Clamp(distance, 0, Length);
            int index = distances.BinarySearch(distance);
            int to = index < 0 ? ~index : Mathf.Max(1, index);
            int from = to - 1;
            float span = distances[to] - distances[from];
            float t = (distance - distances[from]) / span;

            // Cubic Hermite interpolation between arc-length samples gives continuous
            // unit-speed headings at joins. Straight spans reduce to a linear blend.
            var delta = points[to] - points[from];
            var headings = tangents[from];
            var a = headings.start * span - delta;
            var b = delta - headings.end * span;
            var correction = Vector2.Lerp(a, b, t);
            tangent = (delta + (1 - 2*t)*correction + t*(1 - t)*(b - a)).normalized;
            return points[from] + delta * t + t*(1 - t)*correction;
        }
    }
}
