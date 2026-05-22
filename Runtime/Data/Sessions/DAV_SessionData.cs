using System;
using System.Collections.Generic;
using UnityEngine;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Holds all analytics event data for a single runtime session.
    // Used as a plain serializable data container so it can be exported later.
    [Serializable]
    public class DAV_SessionData
    {
        [Serializable]
        public class LoggedEventData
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
            public List<DAV_EventVar> variables = new List<DAV_EventVar>();
        }

        public string sessionId;
        public string createdAtUtc;
        public string sceneName;
        public List<LoggedEventData> loggedEvents = new List<LoggedEventData>();

        public DAV_SessionData() { }

        public DAV_SessionData(string newSessionId, string newCreatedAtUtc, string newSceneName)
        {
            sessionId = newSessionId;
            createdAtUtc = newCreatedAtUtc;
            sceneName = newSceneName;
        }

        public void AddEvent(LoggedEventData eventData)
        {
            if (eventData == null) { return; }
            loggedEvents.Add(eventData);
        }

        public void ClearEvents()
        {
            loggedEvents.Clear();
        }

        public int GetEventCount()
        {
            return loggedEvents != null ? loggedEvents.Count : 0;
        }

        public int GetEventCount(string eventId)
        {
            if (loggedEvents == null || string.IsNullOrWhiteSpace(eventId)) { return 0; }

            int count = 0;

            for (int i = 0; i < loggedEvents.Count; i++)
            {
                LoggedEventData entry = loggedEvents[i];
                if (entry == null || entry.eventId != eventId) { continue; }
                count++;
            }

            return count;
        }
    }
}