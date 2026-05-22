using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Holds imported analytics data loaded from an XML session database file.
    // Used by the visualisation side so the scene view can work without the live logger.
    [Serializable]
    public class DAV_ImportedSessionDatabase
    {
        [Serializable]
        public class ImportedEventVar
        {
            public string variableName;
            public DAV_EventVariableType variableType;

            public string stringValue;
            public int intValue;
            public float floatValue;
            public bool boolValue;
            public Vector2 vector2Value;
            public Vector3 vector3Value;

            public string GetValueAsString()
            {
                return variableType == DAV_EventVariableType.String ? stringValue :
                       variableType == DAV_EventVariableType.Int ? intValue.ToString() :
                       variableType == DAV_EventVariableType.Float ? floatValue.ToString(CultureInfo.InvariantCulture) :
                       variableType == DAV_EventVariableType.Bool ? boolValue.ToString() :
                       variableType == DAV_EventVariableType.Vector2 ? $"{vector2Value.x.ToString(CultureInfo.InvariantCulture)},{vector2Value.y.ToString(CultureInfo.InvariantCulture)}" :
                       variableType == DAV_EventVariableType.Vector3 ? $"{vector3Value.x.ToString(CultureInfo.InvariantCulture)},{vector3Value.y.ToString(CultureInfo.InvariantCulture)},{vector3Value.z.ToString(CultureInfo.InvariantCulture)}" :
                       string.Empty;
            }
        }

        [Serializable]
        public class ImportedLoggedEventData
        {
            public string eventId;
            public string eventDisplayName;
            public string sessionId;
            public string timestampUtc;
            public float timeSinceSessionStart;
            public string sceneName;
            public bool hasPosition;
            public Vector3 worldPosition;
            public string objectName;
            public List<ImportedEventVar> variables = new List<ImportedEventVar>();
        }

        [Serializable]
        public class ImportedSessionData
        {
            public string sessionId;
            public string createdAtUtc;
            public string sceneName;
            public List<ImportedLoggedEventData> loggedEvents = new List<ImportedLoggedEventData>();
        }

        public string databaseId;
        public string createdAtUtc;
        public string lastUpdatedUtc;
        public string sourceFilePath;
        public List<ImportedSessionData> sessions = new List<ImportedSessionData>();

        public int GetSessionCount()
        {
            return sessions != null ? sessions.Count : 0;
        }

        public int GetEventCount()
        {
            if (sessions == null) { return 0; }

            int count = 0;

            for (int i = 0; i < sessions.Count; i++)
            {
                ImportedSessionData session = sessions[i];
                if (session == null || session.loggedEvents == null) { continue; }
                count += session.loggedEvents.Count;
            }

            return count;
        }
    }
}