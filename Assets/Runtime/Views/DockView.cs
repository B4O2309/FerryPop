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
        public Vector2 maxCell = new Vector2(136,133);
        [Header("Garden deck (up to four rows and columns)")]
        public Vector2 gardenGrid = new Vector2(512,540);
        public Vector2 gardenMaxCell = new Vector2(160,168);
        public float NoteOffset { get; private set; }

        // Keep taps, obstacle modules, paths and vehicle positions on one grid.
        internal Vector2 Arrange(Puzzle puzzle, FerryView ferry)
        {
            bool compact = puzzle.Width <= 4 && puzzle.Height <= 4;
            bool tallGarden = compact && puzzle.Height == 4;
            ferry.Arrange(puzzle, compact, tallGarden);
            if (compact)
            {
                grid.sizeDelta = gardenGrid;
                maxCell = gardenMaxCell;
                // The fourth row needs extra room above the rounded corners.
                grid.anchoredPosition += Vector2.up * (tallGarden ? 59 : 74);
                NoteOffset = tallGarden ? 16 : 0;
            }
            else if (puzzle.Height <= 5) grid.anchoredPosition += Vector2.up * 5;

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
