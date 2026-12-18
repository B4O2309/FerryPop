using UnityEngine;
using UnityEngine.UI;

namespace FerryPop
{
    // A shared white UI material and a thin coverage fringe keep resizable
    // paper surfaces crisp without allocating textures per dialog.
    [RequireComponent(typeof(RawImage))]
    internal sealed class PanelCorners : BaseMeshEffect
    {
        [SerializeField] float radius;
        public float Radius
        {
            set { radius=value; graphic.SetVerticesDirty(); }
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || radius<=0 || mesh.currentVertCount==0) return;
            var rect=graphic.rectTransform.rect;
            float r=Mathf.Min(radius,Mathf.Min(rect.width,rect.height)*.5f);
            if (r<.8f) return;
            var vertex=UIVertex.simpleVert;
            mesh.PopulateUIVertex(ref vertex,0);
            var ink=vertex.color;
            var clear=ink;
            clear.a=0;
            mesh.Clear();
            mesh.AddVert(rect.center,ink,Vector2.zero);
            int steps=Mathf.Clamp(Mathf.CeilToInt(r*.4f),4,18);
            int length=(steps+1)*4;
            float feather=Mathf.Min(r,1.15f);
            for (int i=0;i<length;i++)
            {
                int corner=i/(steps+1);
                float angle=(corner+(i%(steps+1))/(float)steps)*Mathf.PI*.5f;
                var unit=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                var p=new Vector2(corner==0 || corner==3?rect.xMax-r:rect.xMin+r,
                    corner<2?rect.yMax-r:rect.yMin+r);
                mesh.AddVert(p+unit*(r-feather),ink,Vector2.zero);
                mesh.AddVert(p+unit*r,clear,Vector2.zero);
                int a=1+i*2,b=1+((i+1)%length)*2;
                mesh.AddTriangle(0,b,a);
                mesh.AddTriangle(a,b,b+1);
                mesh.AddTriangle(b+1,a+1,a);
            }
        }
    }
}
