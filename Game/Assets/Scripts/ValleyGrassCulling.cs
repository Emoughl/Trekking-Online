using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // Hides meadow grass tiles that are far from the camera that is about to render. Near tiles are never touched:
    // a tile is shown again as soon as any point of its bounds is within ShowDistance, and only hidden past HideDistance
    // (the gap stops tiles flickering at the edge). It runs right before each game camera renders, from that camera's
    // real position, so 1P/3P switches, R reset and teleports never draw a frame with near grass missing.
    internal sealed class ValleyGrassCulling : MonoBehaviour
    {
        // Distance from the camera to the nearest point of a 16 m grass tile, in metres.
        public const float ShowDistance = 85f;
        public const float HideDistance = 95f;

        private float showDistance = ShowDistance;
        private float hideDistance = HideDistance;
        private Renderer[] tiles;
        private Bounds[] bounds;
        private bool[] shown;

        public static ValleyGrassCulling Attach(GameObject host, List<Renderer> grassTiles)
        {
            var culling = host.AddComponent<ValleyGrassCulling>();
            culling.tiles = grassTiles.ToArray();
            culling.bounds = new Bounds[culling.tiles.Length];
            culling.shown = new bool[culling.tiles.Length];
            for (int i = 0; i < culling.tiles.Length; i++)
            {
                culling.bounds[i] = culling.tiles[i].bounds;
                culling.shown[i] = culling.tiles[i].enabled;
            }
            return culling;
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeforeRender;
            Camera.onPreCull += Apply;
        }

        // Leave every tile visible when this is switched off, as before culling existed.
        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeRender;
            Camera.onPreCull -= Apply;
            if (tiles == null) return;
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] != null) tiles[i].enabled = true;
                shown[i] = true;
            }
        }

        private void BeforeRender(ScriptableRenderContext context, Camera camera) => Apply(camera);

        private void Apply(Camera camera)
        {
            if (tiles == null || camera.cameraType != CameraType.Game) return;
            Vector3 eye = camera.transform.position;
            float show = showDistance * showDistance, hide = hideDistance * hideDistance;
            for (int i = 0; i < tiles.Length; i++)
            {
                float d = bounds[i].SqrDistance(eye);
                bool visible = shown[i] ? d <= hide : d < show;
                if (visible == shown[i] || tiles[i] == null) continue;
                shown[i] = visible;
                tiles[i].enabled = visible;
            }
        }
    }
}
