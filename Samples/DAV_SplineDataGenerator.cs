using System;
using System.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Data Generator for poster.
    // Generates spoofed analytics data using spline sampling.
    // Can log spline data into the active session and optionally spread logging over time so lifetime-based visualisation works properly.
    public class DAV_SplineDataGenerator : MonoBehaviour
    {
        private enum LogSourceMode
        {
            EventId,
            EventDefinition
        }

        [Header("Input")]
        [SerializeField] private KeyCode generateKey = KeyCode.Y;
        [SerializeField] private KeyCode stopKey = KeyCode.U;

        [Header("Session")]
        [SerializeField] private bool startNewSessionBeforeGenerating = true;
        [SerializeField] private bool exportDatabaseAfterGenerating = true;

        [Header("Timing")]
        [SerializeField] private bool generateOverTime = true;
        [SerializeField] private float totalGenerationDuration = 10f;

        [Header("Spline Generation")]
        [SerializeField] private bool generateSplineData = true;
        [SerializeField] private SplineContainer splineContainer;
        [SerializeField] private int splineIndex;
        [SerializeField] private int splineSampleCount = 5000;
        [SerializeField] private float splineJitterRadiusXZ = 5f;
        [SerializeField] private float splineJitterRadiusY = 1f;
        [SerializeField] private bool splineFlattenY;

        [Header("Discard Check")]
        [SerializeField] private bool discardIntersectingPoints = true;
        [SerializeField] private LayerMask discardLayerMask;
        [SerializeField] private float discardCheckRadius = 0.5f;
        [SerializeField] private int maxPlacementAttemptsPerPoint = 10;

        [Header("Spline Logging")]
        [SerializeField] private LogSourceMode splineLogSourceMode = LogSourceMode.EventDefinition;
        [SerializeField] private DAV_EventDefinition splineEventDefinition;
        [SerializeField] private string splineEventId = "movement_test";

        [Header("Variables")]
        [SerializeField] private string testStringValue = "test";
        [SerializeField] private int testIntValue = 2;
        [SerializeField] private float testFloatValue = 2.5f;
        [SerializeField] private bool testBoolValue = true;
        [SerializeField] private Vector2 testVector2Value = new Vector2(1f, 2f);
        [SerializeField] private Vector3 testVector3Value = new Vector3(1f, 2f, 3f);

        [Header("Debug")]
        [SerializeField] private bool drawDebugPoints = true;
        [SerializeField] private float debugPointSize = 0.1f;

        [SerializeField] private Vector3[] generatedSplinePoints;

        private Coroutine generateRoutine;

        public Vector3[] GeneratedSplinePoints => generatedSplinePoints;

        private void Update()
        {
            if (Input.GetKeyDown(generateKey))
            {
                StartGeneration();
            }

            if (Input.GetKeyDown(stopKey))
            {
                StopGeneration();
            }
        }

        public void StartGeneration()
        {
            if (!CanGenerate())
            {
                return;
            }

            StopGeneration();

            if (startNewSessionBeforeGenerating)
            {
                DAV_DataAnalyticsEventLogger.Instance.StartNewSession();
            }

            BuildGeneratedPoints();

            if (generateOverTime)
            {
                generateRoutine = StartCoroutine(GenerateRoutine());
                return;
            }

            LogAllGeneratedPointsImmediate();

            if (exportDatabaseAfterGenerating)
            {
                DAV_DataAnalyticsEventLogger.Instance.ExportSessionDatabaseToXml(true, true);
            }
        }

        public void StopGeneration()
        {
            if (generateRoutine == null) { return; }
            StopCoroutine(generateRoutine);
            generateRoutine = null;

            if (exportDatabaseAfterGenerating)
            {
                DAV_DataAnalyticsEventLogger.Instance.ExportSessionDatabaseToXml(true, true);
            }
        }

        private bool CanGenerate()
        {
            if (DAV_DataAnalyticsEventLogger.Instance == null)
            {
                Debug.LogWarning("DAV_SplineDataGenerator could not generate because no DAV_DataAnalyticsEventLogger instance exists in the scene.", this);
                return false;
            }

            if (!generateSplineData)
            {
                return false;
            }

            if (splineContainer == null)
            {
                Debug.LogWarning("DAV_SplineDataGenerator could not generate spline data because SplineContainer is missing.", this);
                return false;
            }

            if (splineSampleCount <= 0)
            {
                Debug.LogWarning("DAV_SplineDataGenerator could not generate spline data because splineSampleCount must be greater than zero.", this);
                return false;
            }

            if (discardIntersectingPoints && discardCheckRadius < 0f)
            {
                Debug.LogWarning("DAV_SplineDataGenerator discardCheckRadius cannot be negative.", this);
                return false;
            }

            if (discardIntersectingPoints && maxPlacementAttemptsPerPoint <= 0)
            {
                Debug.LogWarning("DAV_SplineDataGenerator maxPlacementAttemptsPerPoint must be greater than zero.", this);
                return false;
            }

            if (splineLogSourceMode == LogSourceMode.EventDefinition && splineEventDefinition == null)
            {
                Debug.LogWarning("DAV_SplineDataGenerator spline logging is set to EventDefinition but splineEventDefinition is null.", this);
                return false;
            }

            if (splineLogSourceMode == LogSourceMode.EventId && string.IsNullOrWhiteSpace(splineEventId))
            {
                Debug.LogWarning("DAV_SplineDataGenerator spline logging is set to EventId but splineEventId is empty.", this);
                return false;
            }

            return true;
        }

        private void BuildGeneratedPoints()
        {
            if (!generateSplineData)
            {
                generatedSplinePoints = null;
                return;
            }

            Vector3[] tempPoints = new Vector3[splineSampleCount];
            int validCount = 0;

            for (int i = 0; i < splineSampleCount; i++)
            {
                float t = splineSampleCount <= 1 ? 0f : (float)i / (splineSampleCount - 1);

                if (TryBuildSplinePoint(t, out Vector3 point))
                {
                    tempPoints[validCount] = point;
                    validCount++;
                }
            }

            generatedSplinePoints = new Vector3[validCount];

            for (int i = 0; i < validCount; i++)
            {
                generatedSplinePoints[i] = tempPoints[i];
            }
        }

        private bool TryBuildSplinePoint(float t, out Vector3 point)
        {
            point = Vector3.zero;

            if (!discardIntersectingPoints)
            {
                point = GetSplinePointAt(t);
                return true;
            }

            for (int attempt = 0; attempt < maxPlacementAttemptsPerPoint; attempt++)
            {
                Vector3 candidate = GetSplinePointAt(t);

                if (!Physics.CheckSphere(candidate, discardCheckRadius, discardLayerMask, QueryTriggerInteraction.Ignore))
                {
                    point = candidate;
                    return true;
                }
            }

            return false;
        }

        private Vector3 GetSplinePointAt(float t)
        {
            float3 splinePos = splineContainer.EvaluatePosition(splineIndex, t);
            Vector3 point = splinePos;

            if (splineJitterRadiusXZ > 0f || splineJitterRadiusY > 0f)
            {
                Vector2 offsetXZ = UnityEngine.Random.insideUnitCircle * splineJitterRadiusXZ;
                float offsetY = UnityEngine.Random.Range(-splineJitterRadiusY, splineJitterRadiusY);

                point.x += offsetXZ.x;
                point.y += offsetY;
                point.z += offsetXZ.y;
            }

            if (splineFlattenY)
            {
                point.y = transform.position.y;
            }

            return point;
        }

        private IEnumerator GenerateRoutine()
        {
            int totalPointCount = GetTotalPointCount();

            if (totalPointCount <= 0)
            {
                generateRoutine = null;
                yield break;
            }

            float duration = Mathf.Max(0.01f, totalGenerationDuration);
            float stepDelay = duration / totalPointCount;
            int currentSplineIndex = 0;

            for (int i = 0; i < totalPointCount; i++)
            {
                if (generateSplineData && generatedSplinePoints != null && currentSplineIndex < generatedSplinePoints.Length)
                {
                    float splineT = generatedSplinePoints.Length <= 1 ? 0f : (float)currentSplineIndex / (generatedSplinePoints.Length - 1);
                    LogSplinePoint(generatedSplinePoints[currentSplineIndex], currentSplineIndex, splineT);
                    currentSplineIndex++;
                }

                yield return new WaitForSeconds(stepDelay);
            }

            generateRoutine = null;

            if (exportDatabaseAfterGenerating)
            {
                DAV_DataAnalyticsEventLogger.Instance.ExportSessionDatabaseToXml(true, true);
            }

            Debug.Log($"DAV_SplineDataGenerator finished logging [{totalPointCount}] valid spline points.", this);
        }

        private void LogAllGeneratedPointsImmediate()
        {
            if (generateSplineData && generatedSplinePoints != null)
            {
                for (int i = 0; i < generatedSplinePoints.Length; i++)
                {
                    float splineT = generatedSplinePoints.Length <= 1 ? 0f : (float)i / (generatedSplinePoints.Length - 1);
                    LogSplinePoint(generatedSplinePoints[i], i, splineT);
                }
            }

            Debug.Log($"DAV_SplineDataGenerator logged [{GetTotalPointCount()}] valid spline points immediately.", this);
        }

        private void LogSplinePoint(Vector3 point, int sampleIndex, float splineT)
        {
            DAV_EventVar[] vars = BuildVars();

            if (splineLogSourceMode == LogSourceMode.EventDefinition)
            {
                DAV_DataAnalyticsEventLogger.Instance.LogEventNow(splineEventDefinition, point, gameObject, vars);
                return;
            }

            DAV_DataAnalyticsEventLogger.Instance.LogEventNow(splineEventId, point, gameObject, vars);
        }

        private DAV_EventVar[] BuildVars()
        {
            return new DAV_EventVar[]
            {
                new DAV_EventVar("testString", testStringValue),
                new DAV_EventVar("testInt", testIntValue),
                new DAV_EventVar("testFloat", testFloatValue),
                new DAV_EventVar("testBool", testBoolValue),
                new DAV_EventVar("testVector2", testVector2Value),
                new DAV_EventVar("testVector3", testVector3Value)
            };
        }

        private int GetTotalPointCount()
        {
            int total = 0;

            if (generateSplineData && generatedSplinePoints != null)
            {
                total += generatedSplinePoints.Length;
            }

            return total;
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawDebugPoints) { return; }
            if (generatedSplinePoints == null) { return; }

            Gizmos.color = Color.cyan;

            for (int i = 0; i < generatedSplinePoints.Length; i++)
            {
                Gizmos.DrawSphere(generatedSplinePoints[i], debugPointSize);
            }
        }
    }
}