// Uploads one private mesh per sail, keeping the clew and all tied vertices pinned.
using MoreSailwindSails.Sails.Utils.Flutter;
using UnityEngine;

namespace MoreSailwindSails.Sails.Spencer
{
    internal sealed class SpencerCloth
    {
        private readonly SpencerRig rig;
        private readonly SpencerGeometry geometry;
        private readonly SkinnedMeshRenderer renderer;
        private readonly Mesh mesh;
        private readonly Vector3[] vertices;
        private readonly Vector4[] weights;
        private readonly float phase;
        private float side = 1,
            strength,
            previous = -1;
        private double time;

        internal SpencerCloth(
            SpencerRig rig,
            SpencerGeometry geometry,
            SkinnedMeshRenderer renderer,
            SpencerAssetData data
        )
        {
            this.rig = rig;
            this.geometry = geometry;
            this.renderer = renderer;
            mesh = Object.Instantiate(original: renderer.sharedMesh);
            mesh.name = "Spencer instance cloth";
            mesh.MarkDynamic();
            renderer.sharedMesh = mesh;
            vertices = new Vector3[mesh.vertexCount];
            weights = new Vector4[mesh.vertexCount];
            phase = (rig.GetInstanceID() & 1023) * (2 * Mathf.PI / 1024);
            float width = data.Sail.Vertices[0].z - data.Sail.Vertices[SpencerGeometry.Clew].z;
            for (int i = 0; i < vertices.Length; i++)
            {
                var uv = data.Sail.UV[i];
                weights[i] = SailFlutter.PanelWeights(u: uv.x, v: uv.y, width: width);
            }
        }

        internal void InvalidateBounds() => previous = -1;

        internal void Render(float deployment)
        {
            if (deployment <= 0)
            {
                rig.FlutterAudio.Silence();
                strength = 0;
                previous = -1;
                return;
            }
            var sail = rig.Sail;
            bool preview = GameState.currentShipyard && rig.Mast && rig.Boat;
            bool active = SailFlutter.CanAnimate(
                sailing: rig.SailingReady && GameState.playing,
                preview: preview,
                loading: GameState.currentlyLoading,
                updatingOrder: GameState.shipyardUpdatingOrder,
                sunk: sail.damage && sail.damage.sunk
            );
            float oldSide = side,
                oldStrength = strength;
            if (active)
            {
                var wind =
                    Wind.currentWind
                    - (sail.shipRigidbody ? sail.shipRigidbody.velocity : Vector3.zero);
                float pressure = SailBillow.WindLoad(wind: wind, normal: -rig.Frame.right);
                side = SailBillow.FoldSide(
                    current: side,
                    pressure: pressure,
                    deltaTime: Time.deltaTime
                );
                float target = SailFlutter.Strength(
                    capturedWind: preview ? Mathf.Abs(pressure) : sail.GetCapturedWindFraction(),
                    windSpeed: wind.magnitude,
                    shadow: sail.GetCurrentShadowMult()
                );
                strength = SailFlutter.SmoothStrength(
                    current: strength,
                    target: target,
                    deltaTime: Time.deltaTime
                );
                time += Time.deltaTime;
                rig.FlutterAudio.SetFlutter(
                    strength: strength,
                    deployment: deployment,
                    supported: rig.SailingReady
                );
            }
            else
            {
                strength = 0;
                rig.FlutterAudio.Silence();
            }
            if (previous == deployment && oldSide == side && oldStrength == 0 && strength == 0)
                return;
            previous = deployment;
            var waves = SailFlutter.Waves(
                time: time,
                phase: phase,
                strength: strength * deployment
            );
            var frame = renderer.transform.worldToLocalMatrix * rig.ClothBone.localToWorldMatrix;
            var bounds = new Bounds();
            for (int i = 0; i < vertices.Length; i++)
            {
                var p = geometry.VisualVertex(
                    index: i,
                    deployment: deployment,
                    side: side,
                    flutter: SailFlutter.Displacement(weights: weights[i], waves: waves)
                );
                vertices[i] = p;
                var point = frame.MultiplyPoint3x4(point: p);
                if (i == 0)
                    bounds = new Bounds(center: point, size: Vector3.zero);
                else
                    bounds.Encapsulate(point: point);
            }
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            bounds.Expand(amount: .05f);
            renderer.localBounds = bounds;
        }

        internal void Release() => Object.Destroy(obj: mesh);
    }
}
