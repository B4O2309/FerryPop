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

            return Vector2.Min(maxCell, new Vector2(grid.sizeDelta.x / puzzle.Width,
                                                    grid.sizeDelta.y / puzzle.Height));
        }
    }
}
