using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.VFX;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Pushes point cloud data into a Visual Effect Graph using a GraphicsBuffer.
    // This is the bridge between imported analytics points and the actual VFX point cloud shown in scene.
    [ExecuteAlways]
    public class DAV_PointCloudVisualiser : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private VisualEffect visualEffect;

        [Header("VFX Property Names")]
        [SerializeField] private string bufferPropertyName = "PointBuffer";
        [SerializeField] private string countPropertyName = "PointCount";

        [Header("Debug")]
        [SerializeField] private bool logPointCloudActions;

        // gpu-side point buffer sent to the visual effect graph
        private GraphicsBuffer pointBuffer;

        // cached count used for ui/debug display
        private int currentPointCount;

        public VisualEffect VisualEffect => visualEffect;
        public int CurrentPointCount => currentPointCount;

        private void OnDisable()
        {
            ReleaseBuffer();
        }

        private void OnDestroy()
        {
            ReleaseBuffer();
        }

        public void ApplyPoints(List<DAV_VisualisationPoint> points)
        {
            if (visualEffect == null)
            {
                Debug.LogWarning("DAV_PointCloudVisualiser could not apply points because VisualEffect is missing.", this);
                return;
            }

            // if there are no points, just clear the visual effect instead of trying to upload an empty buffer
            if (points == null || points.Count <= 0)
            {
                ClearPoints();
                return;
            }

            // stride must match the point struct layout exactly so the VFX graph reads the buffer correctly
            int stride = Marshal.SizeOf<DAV_VisualisationPoint>();

            // release any previous buffer before making a new one
            ReleaseBuffer();

            pointBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, points.Count, stride);

            DAV_VisualisationPoint[] rawPoints = new DAV_VisualisationPoint[points.Count];

            // copy list into a plain array for buffer upload
            for (int i = 0; i < points.Count; i++)
            {
                DAV_VisualisationPoint src = points[i];

                rawPoints[i] = new DAV_VisualisationPoint
                {
                    position = src.position,
                    color = src.color,
                    size = src.size,
                    intensity = src.intensity
                };
            }

            pointBuffer.SetData(rawPoints);

            // bind the buffer to the exposed VFX Graph property
            if (visualEffect.HasGraphicsBuffer(bufferPropertyName))
            {
                visualEffect.SetGraphicsBuffer(bufferPropertyName, pointBuffer);
            }
            else
            {
                Debug.LogWarning($"DAV_PointCloudVisualiser could not find GraphicsBuffer property [{bufferPropertyName}] on the VisualEffect.", this);
            }

            // update point count and reinitialize so the graph refreshes from the new buffer
            visualEffect.SetInt(countPropertyName, points.Count);
            visualEffect.Reinit();

            currentPointCount = points.Count;

            if (logPointCloudActions)
            {
                Debug.Log($"DAV_PointCloudVisualiser applied [{points.Count}] points to VFX Graph.", this);
            }
        }

        public void ClearPoints()
        {
            if (visualEffect != null)
            {
                // tell the graph there are no points, then reinit so it visually clears
                visualEffect.SetInt(countPropertyName, 0);
                visualEffect.Reinit();
            }

            currentPointCount = 0;
            ReleaseBuffer();

            if (logPointCloudActions)
            {
                Debug.Log("DAV_PointCloudVisualiser cleared point cloud.", this);
            }
        }

        private void ReleaseBuffer()
        {
            if (pointBuffer == null) { return; }
            pointBuffer.Release();
            pointBuffer = null;
        }
    }
}