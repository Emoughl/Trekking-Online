using System;
using UnityEditor;
using UnityEngine;
using P = TrekkingOnline.Prototype.ValleyTrailRockStripMask;

namespace TrekkingOnline.Prototype
{
    internal static class ValleyTrailRockStripAuthoring
    {
        private const string Root = "Assets/Environment/ValleyTrail/";
        private static readonly Vector3[] DesignAnchors =
        {
            new(-32.059418f, 42.022926f, -19.787226f), // Direct_040, frozen dirt control
            new(-35.25926f, 43.274986f, -16.814816f),  // Direct_041, the only new authoring anchor
            new(-38.17566f, 44.365227f, -14.040817f)   // Direct_042, frozen dirt control
        };
        private static readonly Vector2 GravelControl = new(48.118f, -59.169f); // Gentle_030

        // Apply the authored strip after the generator has normalized its in-memory alphamap.
        internal static void ApplyGenerated(TerrainData terrain, float[,,] generated)
        {
            Resolve(terrain, out int rock, out int dirt, out int gravel);
            VerifyControls(generated, dirt, gravel);
            P.Bounds(out int x0, out int z0, out int width, out int height);
            var patch = Window(generated, x0, z0, width, height);
            P.Paint(patch, x0, z0, rock, dirt);
            for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++)
            for (int l = 0; l < generated.GetLength(2); l++)
                generated[z0 + z, x0 + x, l] = patch[z, x, l];
            VerifyControls(generated, dirt, gravel);
        }

        private static void Resolve(TerrainData terrain, out int rock, out int dirt, out int gravel)
        {
            if (terrain.heightmapResolution != 513 || terrain.alphamapWidth != P.Cells || terrain.alphamapHeight != P.Cells
                || terrain.size != ValleyTrailLayout.TerrainSize
                || ValleyTrailLayout.TerrainOrigin != new Vector3((float)P.Origin, 0f, (float)P.Origin))
                throw new InvalidOperationException("Terrain dimensions/origin do not match the authored Direct_041 geometry.");
            var palette = terrain.terrainLayers;
            if (palette == null || palette.Length != 6 || terrain.alphamapLayers != palette.Length)
                throw new InvalidOperationException("Unexpected authored ValleyTrail palette.");
            rock=LayerIndex(palette,"ValleyRock");
            dirt=LayerIndex(palette,"DirectTrailDirt");
            gravel=LayerIndex(palette,"GentleTrailGravel");
            foreach (Vector3 anchor in DesignAnchors)
            {
                float nx=(anchor.x-(float)P.Origin)/P.Cells, nz=(anchor.z-(float)P.Origin)/P.Cells;
                float y=terrain.GetInterpolatedHeight(nx,nz);
                float angle=terrain.GetSteepness(nx,nz);
                if (!(Mathf.Abs(y-anchor.y)<=.2f && angle>=7f && angle<=32f))
                    throw new InvalidOperationException($"Changed Direct geometry at {anchor:F3}: terrainY={y:F3}, angle={angle:F1}°.");
            }
        }

        private static int LayerIndex(TerrainLayer[] layers, string name)
        {
            int index=-1;
            for(int i=0;i<layers.Length;i++)
            {
                TerrainLayer layer=layers[i];
                if(layer==null || !string.Equals(layer.name,name,StringComparison.Ordinal))continue;
                if(index>=0 || AssetDatabase.GetAssetPath(layer)!=Root+name+".terrainlayer")
                    throw new InvalidOperationException("Unexpected or duplicate terrain layer: "+name);
                index=i;
            }
            if(index<0)throw new InvalidOperationException("Missing required terrain layer: "+name);
            return index;
        }

        private static void VerifyControls(float[,,] alpha, int dirt, int gravel)
        {
            void Control(double wx,double wz,int layer)
            {
                int x=P.Cell(wx),z=P.Cell(wz);
                if (P.TargetAtCell(x,z)!=0f || !(alpha[z,x,layer]>=.9f))
                    throw new InvalidOperationException($"Control point no longer outside brush / clean authored surface: ({wx:F3}, {wz:F3}).");
            }
            Control(DesignAnchors[0].x,DesignAnchors[0].z,dirt);
            Control(DesignAnchors[2].x,DesignAnchors[2].z,dirt);
            Control(GravelControl.x,GravelControl.y,gravel);
        }

        private static float[,,] Window(float[,,] source, int x0, int z0, int width, int height)
        {
            var result = new float[height,width,source.GetLength(2)];
            for (int z=0;z<height;z++)
            for (int x=0;x<width;x++)
            for (int layer=0;layer<result.GetLength(2);layer++)
                result[z,x,layer]=source[z0+z,x0+x,layer];
            return result;
        }
    }
}
