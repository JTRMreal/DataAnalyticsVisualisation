using JasonLodge.DataAnalyticsVisualisation;
using UnityEngine;

public class DAV_TestLogger : MonoBehaviour
{
    [SerializeField] private DAV_EventDefinition testEvent;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Q))
        {
            DAV_DataAnalyticsEventLogger.Instance.LogEventNow(
                "test_event",
                transform.position,
                gameObject,
                new DAV_EventVar("testString", "test"),
                new DAV_EventVar("testInt", 2),
                new DAV_EventVar("testFloat", 2.5f),
                new DAV_EventVar("testBool", true),
                new DAV_EventVar("testVector2", new Vector2(1, 2)),
                new DAV_EventVar("testVector3", new Vector3(1, 2, 3))
            );
        }

        if (Input.GetKeyDown(KeyCode.W))
        {
            DAV_DataAnalyticsEventLogger.Instance.LogEventNow(
                testEvent,
                transform.position,
                gameObject,
                new DAV_EventVar("testString", "test"),
                new DAV_EventVar("testInt", 2),
                new DAV_EventVar("testFloat", 2.5f),
                new DAV_EventVar("testBool", true),
                new DAV_EventVar("testVector2", new Vector2(1, 2)),
                new DAV_EventVar("testVector3", new Vector3(1, 2, 3))
            );
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            DAV_DataAnalyticsEventLogger.Instance.EndCurrentSession();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            DAV_DataAnalyticsEventLogger.Instance.StartNewSession();
        }

        if (Input.GetKeyDown(KeyCode.T))
        {
            DAV_DataAnalyticsEventLogger.Instance.ExportSessionDatabaseToXml(true, true);
        }
    }
}