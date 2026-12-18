using System.Collections.Generic;
using UnityEngine;

namespace FerryPop
{
    public sealed partial class HarborGame
    {
        const int MousePointer = -1;
        // Finger IDs are stable across frames. Touch array indices are not.
        readonly List<(int id, int cell)> presses = new(5);
        readonly List<Touch> starts = new(5);
        readonly List<Touch> updates = new(5);
        int previewCell = NoCell;

        bool CanBoard => mode==ScreenMode.Play && !boosting && queued==Boost.None &&
            puzzle.Status==GameStatus.Playing;

        void CancelPress()
        {
            presses.Clear();
            ShowPreview(NoCell);
        }

        void ShowPreview(int cell)
        {
            if (cell==previewCell) return;
            if (previewCell!=NoCell) yard.ClearPreview();
            previewCell=cell;
            if (cell!=NoCell) yard.Preview(cell);
        }

        void ReadPointer()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!ReadCanvasContacts())
#endif
            {
                int count=Input.touchCount;
                if (count>0) ReadTouches(count);
                else ReadMouse();
            }

            if (!CanBoard) CancelPress();
            else ShowPreview(presses.Count==0 ? NoCell : presses[presses.Count-1].cell);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // Native browser events retain every release between Unity frames.
        // A contact uses four ints: id, phase and normalized canvas coordinates.
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern int FerryPop_ReadContacts([System.Runtime.InteropServices.Out] int[] target,int maxEvents);
        readonly int[] contacts=new int[128*4];

        bool ReadCanvasContacts()
        {
            int count=FerryPop_ReadContacts(contacts,contacts.Length/4);
            if (count<0) return false;
            for (int j=0;j<count;j++)
            {
                int k=j*4,id=contacts[k];
                var phase=(TouchPhase)contacts[k+1];
                var point=new Vector2(contacts[k+2]*(Screen.width/65536f),contacts[k+3]*(Screen.height/65536f));
                int i=presses.Count-1;
                while (i>=0 && presses[i].id!=id) i--;
                if (phase==TouchPhase.Began)
                {
                    if (i>=0) presses.RemoveAt(i);
                    if (Press(point,id)) break;
                }
                else if (i>=0) TrackPress(i,point,phase);
            }
            return true;
        }
#endif

        void ReadTouches(int count)
        {
            starts.Clear();
            updates.Clear();
            for (int i=0;i<count;i++)
            {
                var touch=Input.GetTouch(i);
                if (touch.phase==TouchPhase.Began) starts.Add(touch);
                else updates.Add(touch);
            }

            // Resolve releases in press order before looking up newly opened paths.
            // A finger that disappears (interrupted gesture) never commits a move.
            for (int i=0;i<presses.Count;)
            {
                if (!TakeUpdate(presses[i].id,out var t)) presses.RemoveAt(i);
                else if (TrackPress(i,t.position,t.phase)) i++;
            }
            foreach (var start in starts)
            {
                int index=presses.Count;
                if (Press(start.position,start.fingerId)) break;
                // A quick tap can start and end in a single rendered frame.
                if (index<presses.Count && TakeUpdate(start.fingerId,out var t))
                    TrackPress(index,t.position,t.phase);
            }
        }

        bool TakeUpdate(int finger,out Touch touch)
        {
            for (int i=0;i<updates.Count;i++)
            {
                if (updates[i].fingerId!=finger) continue;
                touch=updates[i];
                updates.RemoveAt(i);
                return true;
            }
            touch=default;
            return false;
        }

        void ReadMouse()
        {
            if (presses.Count>0 && presses[0].id!=MousePointer) CancelPress();
            var p=(Vector2)Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
            {
                CancelPress();
                Press(p,MousePointer);
            }
            if (presses.Count==0) return;
            if (Input.GetMouseButtonUp(0)) TrackPress(0,p,TouchPhase.Ended);
            else if (Input.GetMouseButton(0)) TrackPress(0,p,TouchPhase.Moved);
            else CancelPress();
        }

        // Consume the rest of this frame on a UI action so no tap leaks through
        // a closing dialog or applies to a newly created board.
        bool Press(Vector2 p,int id)
        {
            if (mode!=ScreenMode.Play) { CancelPress(); DialogTap(p); return true; }
            if(lesson!=null && Hit(p,lessonSkip))
            {
                CancelPress();
                sound.Play("click");
                EndLesson(false);
                return true;
            }
            if (Hit(p,speaker.rectTransform))
            {
                sound.Toggle();
                SetSpeakerIcon();
                StartCoroutine(Bounce(speaker.rectTransform));
                return true;
            }
            if (Hit(p,actionRestart))
            {
                sound.Play("click");
                Load(current);
                StartCoroutine(Bounce(actionRestart));
                return true;
            }
            if (Hit(p,actionUndo)) { Undo(); return true; }
            if (boosting || queued!=Boost.None) return true;
            if (Hit(p,hud.reserve)) { Request(Boost.Reserve); return true; }
            if (Hit(p,hud.magnet)) { Request(Boost.Magnet); return true; }
            if (Hit(p,hud.shuffle)) { Request(Boost.Shuffle); return true; }
            if (Hit(p,actionHint)) { Hint(); return true; }
            if (Hit(p,hud.levels))
            {
                CancelPress();
                sound.Play("click");
                if (animating)
                {
                    if (puzzle.Status!=GameStatus.Playing) return true;
                    Redraw();
                }
                SelectPage(current/hud.picker.PageSize);
                return true;
            }
            if (!CanBoard) return true;
            int cell=CellAt(p);
            if (cell==NoCell || (cell>=0 && puzzle[cell]=='.')) return false;
            if (cell>=0 && !puzzle.CanMove(cell))
            {
                sound.Play("block");
                Message(puzzle[cell]=='#'?"Khối chắn cố định. Hãy đi vòng.":yard.BlockMessage(cell),true);
                StartCoroutine(yard.Block(cell));
                return false;
            }
            presses.Add((id,cell));
            return false;
        }

        // Return true only while this contact is still holding its original car.
        bool TrackPress(int index,Vector2 p,TouchPhase phase)
        {
            int cell=presses[index].cell;
            bool valid=phase!=TouchPhase.Canceled && CanBoard && CellAt(p)==cell &&
                (cell<0 ? puzzle.CanReturn(-1-cell) : puzzle.CanMove(cell));
            if (valid && phase!=TouchPhase.Ended) return true;
            presses.RemoveAt(index);
            if (valid && LessonAllows(cell) && puzzle.TryMove(cell,out var move))
            {
                // Recompute the remaining finger's path against the new board.
                ShowPreview(NoCell);
                Dispatch(move);
            }
            return false;
        }
    }
}
