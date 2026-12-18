namespace FerryPop
{
    // Supply a lesson only when the actual configuration still supports it.
    // Simulate on a clone to avoid touching the player's wallet or history.
    public static class FirstVoyage
    {
        public static int[] Route(LevelData level,Puzzle puzzle)
        {
            int[] steps=level.id==1 ? new[]{6,8,12} :
                level.id==2 ? new[]{5,9,7,13} : null;
            if(steps==null || puzzle.Turns!=0) return null;
            string order=level.id==1 ? "RRR" : "BYBB";
            var copy=puzzle.Clone();
            for(int i=0;i<steps.Length;i++)
            {
                if(!copy.TryMove(steps[i],out var move) || move.Color!=order[i]
                    || move.Matched!=(i==steps.Length-1)) return null;
            }
            if(copy.Tray!=(level.id==1 ? "" : "Y")) return null;
            return Solver.Solve(copy,20000).Moves!=null ? steps : null;
        }
    }
}
