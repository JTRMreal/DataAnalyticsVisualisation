using System;
using System.Collections.Generic;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Holds a runtime list of analytics sessions.
    // Used for iterating through multiple sessions later for visualisation, export, or filtering.
    [Serializable]
    public class DAV_SessionDatabase
    {
        public string databaseId;
        public string createdAtUtc;
        public string lastUpdatedUtc;
        public List<DAV_SessionData> sessions = new List<DAV_SessionData>();

        public DAV_SessionDatabase()
        {
            databaseId = Guid.NewGuid().ToString("N");
            createdAtUtc = DateTime.UtcNow.ToString("o");
            lastUpdatedUtc = createdAtUtc;
        }

        public void AddSession(DAV_SessionData session)
        {
            if (session == null) { return; }
            sessions.Add(session);
            Touch();
        }

        public void RemoveSession(DAV_SessionData session)
        {
            if (session == null) { return; }
            sessions.Remove(session);
            Touch();
        }

        public void ClearSessions()
        {
            sessions.Clear();
            Touch();
        }

        public DAV_SessionData GetSessionById(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId)) { return null; }

            for (int i = 0; i < sessions.Count; i++)
            {
                DAV_SessionData session = sessions[i];
                if (session == null || session.sessionId != sessionId) { continue; }
                return session;
            }

            return null;
        }

        public int GetSessionCount()
        {
            return sessions != null ? sessions.Count : 0;
        }

        // updates the database timestamp when sessions or events change
        public void Touch()
        {
            lastUpdatedUtc = DateTime.UtcNow.ToString("o");
        }
    }
}