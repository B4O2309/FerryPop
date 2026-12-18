using UnityEngine;

namespace FerryPop
{
    public sealed class DockView : MonoBehaviour
    {
        [Tooltip("The centre and extent of the playable area, relative to the dock centre.")]
        public RectTransform grid;
        [Tooltip("Upper limit of the turning lane below the berths.")]
        public RectTransform exit;
        [Range(.1f,.49f)] public float turnRadius = .44f;
        [Tooltip("Limit the spacing of grids with fewer than three rows or columns.")]
        public Vector2 maxCell = new Vector2(250,250);

        // Keep taps, obstacle modules, paths and vehicle positions on one grid.
        internal Vector2 Arrange(Puzzle puzzle, FerryView ferry)
        {
            ferry.Arrange(puzzle);
            // The shipped maps have an empty turning lane in row zero.
            // A designer may also place cars there. Leave enough room for
            // the shelf before sizing those boards, including on undo.
            if (puzzle.HasTopRowCars)
            {
                var hull=(RectTransform)ferry.transform;
                float firstBay=-hull.anchoredPosition.y+ferry.LocalBay(0).y;
                float clearance=firstBay+ferry.berths[0].sizeDelta.y*1.5f+12;
                float gridTop=-((RectTransform)transform).anchoredPosition.y-grid.anchoredPosition.y-grid.sizeDelta.y*.5f;
                float inset=Mathf.Max(0,clearance-gridTop);
                grid.sizeDelta-=Vector2.up*inset;
                grid.anchoredPosition-=Vector2.up*(inset*.5f);
            }
            var step = Vector2.Min(maxCell, new Vector2(grid.sizeDelta.x / puzzle.Width,
                                                         grid.sizeDelta.y / puzzle.Height));
            var edge = puzzle.Border;
            if (!edge.Active) return step;

            // The envelope stays centred. Each inset consumes a fraction of
            // the FINAL cell, just as it does on the designer's canvas.
            Vector2 count = new Vector2(puzzle.Width, puzzle.Height);
            Vector2 outer = Vector2.Scale(step, count);
            float cols = count.x + (2 * edge.thickness + edge.left + edge.right) * .01f;
            float rows = count.y + (2 * edge.thickness + edge.top + edge.bottom) * .01f;
            step = new Vector2(outer.x / cols, outer.y / rows);
            grid.sizeDelta = Vector2.Scale(step, count);
            grid.anchoredPosition += new Vector2((edge.left - edge.right) * step.x,
                                                 (edge.bottom - edge.top) * step.y) * .005f;
            return step;
        }
    }
}
