using System;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace FerryPop
{
    // The designer's perimeter is one continuous moulded rail. Derive a
    // distance field from the union of the edge strips and painted cells,
    // so shared seams never become visible when adjacent cells are painted.
    internal sealed class DeckRim : IDisposable
    {
        Puzzle owner;
        Texture2D texture;
        const int Padding = 24;
        const float Density = .75f;

        public void Attach(RectTransform parent, Puzzle puzzle, Vector2 start, Vector2 step, float aisleBottom)
        {
            if (owner != puzzle) Dispose();
            var edge = puzzle.Border;
            if (!edge.Active) return;

            // Keep the common loading aisle clear above every gate. Even a
            // contour painted at zero thickness has a narrow outer binding.
            float Lip(float cell, int extra) => 7 + cell * (edge.thickness + extra) * .01f;
            // Let the lip meet the original inflated hull. The inset itself
            // is always measured from the playable edge, never from the art.
            const float rail = 52, stern = 1300;
            float Join(float nominal, float gap) => Clamp(gap, nominal, nominal + 85);
            float left = Join(Lip(step.x, edge.left), start.x - rail);
            float right = Join(Lip(step.x, edge.right), 900 - rail - start.x - puzzle.Width * step.x);
            float top = Min(Lip(step.y, edge.top), start.y - aisleBottom);
            float bottom = Join(Lip(step.y, edge.bottom), stern - start.y - puzzle.Height * step.y);
            var size = new Vector2(left + step.x * puzzle.Width + right,
                                   top + step.y * puzzle.Height + bottom);
            var center = start - new Vector2(left, top) + size * .5f;
            int w = CeilToInt(size.x * Density) + 2 * Padding;
            int h = CeilToInt(size.y * Density) + 2 * Padding;
            if (owner != puzzle || !texture)
            {
                var origin = new Vector2(left, top) * Density + Vector2.one * Padding;
                var pixels = Bake(w, h, origin, step * Density, puzzle,
                    (888 - start.y + top) * Density + Padding);
                texture = new Texture2D(w, h, TextureFormat.RGBA32, false) {
                    name = "Cloud Port • moulded perimeter", wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
                };
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                owner = puzzle;
            }
            var rect = Ui.Group(parent, "Deck perimeter", center.x, center.y, w / Density, h / Density);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.uvRect = new Rect(0, 1, 1, -1);
            image.raycastTarget = false;
        }

        public void Dispose()
        {
            if (texture)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(texture);
                else UnityEngine.Object.DestroyImmediate(texture);
            }
            texture = null;
            owner = null;
        }

        // Top-down, in texture pixels. The playable gate above an unpainted
        // first-row cell extends through the top inset, never across a wall.
        static Color32[] Bake(int w, int h, Vector2 start, Vector2 cell, Puzzle puzzle, float bandY)
        {
            var field = new float[w*h];
            var pixels = new Color32[w*h];
            float unit = Min(cell.x, cell.y);
            float corner = Min(unit*.74f, Min(w-2*Padding,h-2*Padding)*.33f);
            for (int y = 0; y < h; y++)
            {
                int row = Max(0, FloorToInt((y+.5f-start.y)/cell.y));
                for (int x = 0; x < w; x++)
                {
                    int col = FloorToInt((x+.5f-start.x)/cell.x);
                    float u = Max(0, corner + Padding - Min(x, w-1-x));
                    float v = Max(0, corner + Padding - (h-1-y));
                    bool solid = x >= Padding && y >= Padding && x < w-Padding && y < h-Padding &&
                        u*u + v*v <= corner*corner &&
                        (col < 0 || col >= puzzle.Width || row >= puzzle.Height ||
                         puzzle.IsBorder(row*puzzle.Width+col));
                    field[y*w+x] = solid ? 999 : -999;
                }
            }

            // Chamfer distance followed by a separable low-pass filter.
            // Two linear sweeps keep cost independent of contour complexity.
            Sweep(field,w,h,1);
            Sweep(field,w,h,-1);
            var work = new float[field.Length];
            // Do not soften away a thin side wall.
            float narrow = Min(Min(start.x, w - start.x - cell.x*puzzle.Width),
                               h - start.y - cell.y*puzzle.Height) - Padding;
            int round = Clamp(RoundToInt(Min(unit * .206f, narrow * .7f)), 2, Padding-2);
            Blur(field,work,w,h,round);
            Blur(work,field,h,w,round);
            Blur(field,work,w,h,2);
            Blur(work,field,h,w,2);

            float bevel = unit * .238f;
            int drop = Max(3, RoundToInt(unit * .085f));
            for (int y = 2; y < h-2; y++)
            for (int x = 2; x < w-2; x++)
            {
                int i = y*w+x;
                float d = field[i];
                float below = field[Max(0,y-drop)*w+x];
                if (d < -2 && below < -4) continue;
                float cast = Smooth(-4,2,below);
                float seam = Min(Min(x, w-1-x),h-1-y) - Padding;
                float blend = Smooth(-1,13,seam);
                var shade = new Color(.16f,.13f,.32f,cast*.45f*blend);
                if (d < -1)
                {
                    pixels[i] = shade;
                    continue;
                }

                float dx = (field[i+2] - field[i-2])*.25f;
                float dy = (field[i+2*w] - field[i-2*w])*.25f;
                float slope = 1 - Smooth(0,bevel,d);
                float sun = (.55f*dx + .84f*dy) * slope;
                float light = Clamp01(.82f + .52f*sun - .28f*slope);
                // Soft vinyl, a shallow inset seam and the twin red bands
                // that continue from the side of the ferry.
                var cream = Color.Lerp(new Color(.58f,.31f,.28f),new Color(1,.904f,.794f),light);
                cream = Color.Lerp(cream,new Color(1,.97f,.89f),Smooth(.53f,.92f,light));
                float inset = Smooth(.215f,.34f,d/unit);
                float groove = 1-Smooth(.006f,.04f,Abs(d/unit-.25f));
                cream = Color.Lerp(cream,new Color(1,.855f,.728f),inset*.42f);
                cream = Color.Lerp(cream,new Color(.80f,.517f,.43f),groove*.35f);
                float stripe = 1-Smooth(10f,13f,Abs(Abs((y-bandY)/Density)-17));
                var coral = Color.Lerp(new Color(.68f,.10f,.125f),new Color(1,.36f,.34f),light);
                Color surface = Color.Lerp(cream,coral,stripe);
                float shine = Smooth(.28f,.8f,sun) * Smooth(0,3,d);
                surface = Color.Lerp(surface, Color.white, shine*.88f);
                surface *= 1 - .09f*(1-Smooth(0,3,d));
                float cover = Smooth(-1,1,d);
                var result = Color.Lerp(shade,surface,cover);
                result.a = cover*blend+(1-cover)*shade.a;
                pixels[i] = result;
            }

            // Match the brass fasteners already moulded into the hull. Only
            // wide rails have a flat face clear of the bevel and the red bands.
            float endX = start.x + cell.x*puzzle.Width;
            float endY = start.y + cell.y*puzzle.Height;
            float radius = Min(12 * Density, unit * .09f);
            void RailStuds(float outer, float inner)
            {
                if (Abs(inner - outer) < Max(unit * .62f, 8 * radius)) return;
                float x = (outer + inner) * .5f;
                float inset = unit * .38f;
                if (bandY - start.y > inset + 30 * Density + 2 * radius)
                    Stud(pixels, w, x, start.y + inset, radius);
                if (endY - bandY > inset + 30 * Density + 2 * radius)
                    Stud(pixels, w, x, endY - inset, radius);
            }
            RailStuds(Padding, start.x);
            RailStuds(w - Padding, endX);
            if (h - Padding - endY >= Max(unit * .62f, 8 * radius) &&
                endX - start.x >= 2 * unit && endY > bandY + 30 * Density)
            {
                float y = (h - Padding + endY) * .5f;
                Stud(pixels, w, start.x + cell.x * .5f, y, radius);
                Stud(pixels, w, endX - cell.x * .5f, y, radius);
            }

            // End caps and outer elbows of painted sections.
            bool Painted(int x,int y) => x >= 0 && y >= 0 && x < puzzle.Width &&
                y < puzzle.Height && puzzle.IsBorder(y*puzzle.Width+x);
            for (int y=0; y<puzzle.Height; y++)
            for (int x=0; x<puzzle.Width; x++)
            {
                if (!Painted(x,y)) continue;
                if (Painted(x-1,y) && Painted(x+1,y) || Painted(x,y-1) && Painted(x,y+1)) continue;
                if (x>0 && x<puzzle.Width-1 && y>0 && y<puzzle.Height-1 &&
                    (Painted(x-1,y)||Painted(x+1,y)) && (Painted(x,y-1)||Painted(x,y+1))) continue;
                Stud(pixels,w,start.x+(x+.5f)*cell.x,start.y+(y+.5f)*cell.y,unit*.094f);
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
