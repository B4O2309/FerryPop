using System;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace FerryPop
{
    // The hull is one RawImage. A material on that image moves its inner edge
    // to the perimeter of the grid, without adding a second frame over it.
    internal sealed class DeckRim : IDisposable
    {
        Puzzle owner;
        Texture2D contour;
        Material hullMaterial;
        const int Resolution = 675;
        const float Span = 900, FieldTop = 450;
        const float Density = Resolution / Span;

        public void Attach(RawImage hull, Puzzle puzzle, Vector2 start, Vector2 step, float aisleBottom)
        {
            if (owner != puzzle) Dispose();
            if (!puzzle.Border.Active) return;

            if (!hullMaterial)
            {
                var shader = Resources.Load<Shader>("Art/Harbor/CloudHull");
                if (!shader || !shader.isSupported)
                    throw new InvalidOperationException("Cloud Port hull shader unavailable.");
                var pixels = Bake(start, step, aisleBottom, puzzle);
                contour = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false) {
                    name = "Cloud Port • inner face", wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
                };
                contour.SetPixels32(pixels);
                contour.Apply(false, true);
                hullMaterial = new Material(shader) {
                    name = "Cloud Port • continuous hull", hideFlags = HideFlags.DontSave
                };
                hullMaterial.SetTexture("_Face", contour);
                hullMaterial.SetVector("_Area", new Vector4(0, FieldTop, Span, Span));
                owner = puzzle;
            }
            var rect = hull.rectTransform;
            Vector2 position = ((RectTransform)rect.parent).anchoredPosition + rect.anchoredPosition;
            Vector2 size = rect.rect.size;
            hullMaterial.SetVector("_Hull", new Vector4(position.x-size.x*.5f, -position.y-size.y*.5f,
                size.x, size.y));
            hull.material = hullMaterial;
        }

        public void Dispose()
        {
            Release(hullMaterial);
            Release(contour);
            hullMaterial = null;
            contour = null;
            owner = null;
        }

        static void Release(UnityEngine.Object item)
        {
            if (!item) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(item);
            else UnityEngine.Object.DestroyImmediate(item);
        }

        // Top-down canvas space. Only the opening has a boundary. The solid
        // region continues past the silhouette on the left, right and stern.
        static Color32[] Bake(Vector2 start, Vector2 step, float aisleBottom, Puzzle puzzle)
        {
            const int w = Resolution, h = Resolution;
            var field = new float[w*h];
            var pixels = new Color32[w*h];
            Vector2 end = start + Vector2.Scale(step, new Vector2(puzzle.Width,puzzle.Height));
            float cap = Max(aisleBottom, start.y - 7 - step.y *
                (puzzle.Border.thickness + puzzle.Border.top) * .01f);
            float unit = Min(step.x, step.y);
            float shoulderEnd = Clamp(start.y + unit*.12f, 579, 665);
            for (int y=0; y<h; y++)
            {
                float py = FieldTop + (y+.5f)/Density;
                // Flow from the original neck below the cockpit to the two
                // side walls. At the first cars the full cell width is clear.
                float neck = 72 + 21 * (1-Smooth(458,533,py));
                float t = Smooth(524,shoulderEnd,py);
                float left = Lerp(neck,start.x,t);
                float right = Lerp(Span-neck,end.x,t);
                int row = Max(0,FloorToInt((py-start.y)/step.y));
                for (int x=0; x<w; x++)
                {
                    float px = (x+.5f)/Density;
                    int col = Clamp(FloorToInt((px-start.x)/step.x),0,puzzle.Width-1);
                    bool solid = px<left || px>=right || py>=end.y ||
                        (py>=cap && row<puzzle.Height && puzzle.IsBorder(row*puzzle.Width+col));
                    field[y*w+x] = solid ? 999 : -999;
                }
            }

            Sweep(field,w,h,1);
            Sweep(field,w,h,-1);
            // The sweeps skip the first and last scanlines. Extend the
            // measured distance into that guard texel before blurring so a
            // sentinel cannot leave a horizontal crease across the shoulder.
            Array.Copy(field,w,field,0,w);
            Array.Copy(field,(h-2)*w,field,(h-1)*w,w);
            for (int i=0; i<field.Length; i+=w)
            {
                field[i]=field[i+1];
                field[i+w-1]=field[i+w-2];
            }
            var work = new float[field.Length];
            int round = Clamp(RoundToInt(unit * Density * .245f), 8, 29);
            Blur(field,work,w,h,round);
            Blur(work,field,h,w,round);
            Blur(field,work,w,h,3);
            Blur(work,field,h,w,3);

            // Shade only the inside of the rolled edge and its contact shadow.
            // The existing outside highlight, fasteners and silhouette stay intact.
            float bevel = Clamp(unit*.26f,22,38);
            for (int y=2; y<h-2; y++)
            for (int x=2; x<w-2; x++)
            {
                int i = y*w+x;
                float d = field[i]/Density;
                if (d < -28) continue;
                float nx = (field[i+2] - field[i-2])*.25f;
                float ny = (field[i+2*w] - field[i-2*w])*.25f;
                float sun = Clamp(.5f*nx + .8f*ny,-1,1);
                float cast = Smooth(-20 - 7*sun,1,d);
                var shadow = new Color(.12f,.10f,.28f,cast*.44f);
                if (d < -1.1f)
                {
                    pixels[i] = shadow;
                    continue;
                }
                float lip = 1-Smooth(0,bevel,d);
                float glint = 1-Smooth(0,bevel*.58f,Abs(d-bevel*.48f));
                float edge = 1-Smooth(0,3.3f,d);
                float light = Clamp01(.60f + .42f*sun);
                var cream = Color.Lerp(new Color(1,.895f,.8f),new Color(1,.945f,.858f),
                    Smooth(14,95,d));
                var roll = Color.Lerp(new Color(.67f,.388f,.33f),new Color(1,.935f,.837f),light);
                cream = Color.Lerp(cream,roll,lip);
                cream = Color.Lerp(cream,new Color(1,1,.973f),glint*light*light*.92f);
                // Match the two red bands painted on the original hull.
                float band = FieldTop+(y+.5f)/Density-885-lip*3;
                float cross = band - (band < 0 ? -21 : 21);
                float dist = Abs(cross);
                float crest = 1-Smooth(0,12,Abs(cross+5));
                var red = Color.Lerp(new Color(.954f,.228f,.218f),new Color(.69f,.075f,.12f),
                    lip*(1-light)*.91f);
                red = Color.Lerp(red,new Color(1,.594f,.52f),crest*.31f+glint*light*.44f);
                cream = Color.Lerp(cream,Color.white,.69f*(1-Smooth(0,2,Abs(cross+12))));
                var surface = Color.Lerp(cream,red,1-Smooth(10.6f,12.2f,dist));
                surface *= 1 - edge*(.15f-.08f*light);
                surface.a = 1;
                pixels[i] = Color.Lerp(shadow,surface,Smooth(-1.1f,1.1f,d));
            }

            // Across a wide stern there is room for a pair of fasteners
            // between the bevel and the message panel.
            const float panelTop = 1286;
            if (panelTop-end.y > 2*bevel)
            {
                float y = ((panelTop+end.y)*.5f-FieldTop)*Density;
                Stud(pixels,w,.25f*w,y,11*Density);
                Stud(pixels,w,.75f*w,y,11*Density);
            }

            // Retain a fastener on the tips of hand-painted peninsulas.
            // Plain rails already have a single row on the original hull.
            bool Painted(int x,int y) => x >= 0 && y >= 0 && x < puzzle.Width &&
                y < puzzle.Height && puzzle.IsBorder(y*puzzle.Width+x);
            for (int y=0; y<puzzle.Height; y++)
            for (int x=0; x<puzzle.Width; x++)
            {
                if (!Painted(x,y)) continue;
                if (Painted(x-1,y) && Painted(x+1,y) || Painted(x,y-1) && Painted(x,y+1)) continue;
                if (x>0 && x<puzzle.Width-1 && y>0 && y<puzzle.Height-1 &&
                    (Painted(x-1,y)||Painted(x+1,y)) && (Painted(x,y-1)||Painted(x,y+1))) continue;
                Stud(pixels,w,(start.x+(x+.5f)*step.x)*Density,
                    (start.y-FieldTop+(y+.5f)*step.y)*Density,Min(unit*.094f,12)*Density);
            }
            return pixels;
        }

        static float Smooth(float from, float to, float x)
        {
            float t = Clamp01((x-from)/(to-from));
            return t*t*(3-2*t);
        }

        static void Stud(Color32[] pixels, int width, float cx, float cy, float radius)
        {
            int bound = CeilToInt(radius*1.6f);
            for(int y = (int)cy-bound; y <= (int)cy+bound; y++)
            for(int x = (int)cx-bound; x <= (int)cx+bound; x++)
            {
                float u = (x-cx)/radius, v = (y-cy)/radius;
                float r = Sqrt(u*u+v*v);
                int i = y*width+x;
                float shade = Clamp01(1.45f-Sqrt(u*u+(v-.32f)*(v-.32f)));
                Color baseColor = Color.Lerp(pixels[i],new Color(.45f,.18f,.07f),shade*.86f);
                float value = Clamp01(1-r*r*.56f-.18f*u-.35f*v);
                Color gold = Color.Lerp(new Color(.68f,.26f,.02f),new Color(1,.8f,.12f),value);
                gold = Color.Lerp(gold,new Color(1,1,.85f),
                    1-Smooth(.025f,.19f,(u+.28f)*(u+.28f)+(v+.4f)*(v+.4f)));
                pixels[i] = Color.Lerp(baseColor,gold,1-Smooth(.87f,1.03f,r));
            }
        }

        static void Sweep(float[] f, int w, int h, int dir)
        {
            int end = dir == 1 ? h-1 : 0;
            for (int y = dir == 1 ? 1 : h-2; y != end; y += dir)
            for (int x = dir == 1 ? 1 : w-2; x != (dir == 1 ? w-1 : 0); x += dir)
            {
                int i = y*w+x, prev = i-dir*w;
                float s = f[i] < 0 ? -1 : 1;
                float axis = Min(f[prev]*s,f[i-dir]*s);
                float diag = Min(f[prev-1]*s,f[prev+1]*s);
                f[i] = s*Min(Abs(f[i]), Min(axis<0 ? .5f : axis+1,diag<0 ? .7071f : diag+1.4142f));
            }
        }

        // Write the transposed result so the vertical pass also reads consecutively.
        static void Blur(float[] src,float[] dst,int w,int h,int radius)
        {
            float factor = 1f/(2*radius+1);
            for(int y=0; y<h; y++)
            {
                int row = y*w;
                float sum = src[row]*(radius+1);
                for(int k=1;k<=radius;k++) sum += src[row+k];
                for(int x=0;x<w;x++)
                {
                    dst[x*h+y] = sum*factor;
                    sum += src[row+Min(x+radius+1,w-1)] - src[row+Max(0,x-radius)];
                }
            }
        }
    }
}
