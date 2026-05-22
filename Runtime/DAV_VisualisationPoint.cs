using UnityEngine;
using UnityEngine.VFX;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Holds one point for point cloud visualisation.
    // Made from imported analytics data and pushed into a graphics buffer for vfx Graph.
    [VFXType(VFXTypeAttribute.Usage.GraphicsBuffer)]
    public struct DAV_VisualisationPoint
    {
        public Vector3 position;
        public Vector4 color;
        public float size;
        public float intensity;

        public DAV_VisualisationPoint(Vector3 newPosition, Color newColor, float newSize, float newIntensity)
        {
            position = newPosition;
            color = new Vector4(newColor.r, newColor.g, newColor.b, newColor.a);
            size = newSize;
            intensity = newIntensity;
        }
    }
}