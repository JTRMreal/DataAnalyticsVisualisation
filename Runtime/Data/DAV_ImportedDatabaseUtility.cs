using System;
using System.Collections.Generic;

namespace JasonLodge.DataAnalyticsVisualisation
{
    // Summary: Utility methods for imported session databases.
    // Used when the visualiser needs to combine multiple imported XML databases into one bigger dataset.
    // This works on the imported visualisation-side data, not the live runtime logger data.
    public static class DAV_ImportedDatabaseUtility
    {
        public static DAV_ImportedSessionDatabase Merge(DAV_ImportedSessionDatabase a, DAV_ImportedSessionDatabase b)
        {
            // if one side is missing just return the other one
            if (a == null) { return b; }
            if (b == null) { return a; }

            DAV_ImportedSessionDatabase merged = new DAV_ImportedSessionDatabase
            {
                // merged database gets its own fresh id and timestamps
                databaseId = Guid.NewGuid().ToString("N"),
                createdAtUtc = DateTime.UtcNow.ToString("o"),
                lastUpdatedUtc = DateTime.UtcNow.ToString("o"),
                sourceFilePath = BuildMergedSourcePath(a.sourceFilePath, b.sourceFilePath)
            };

            // keep a set of used session ids so merged sessions don't end up with duplicate ids
            HashSet<string> usedSessionIds = new HashSet<string>();

            CopySessionsInto(merged, a, usedSessionIds);
            CopySessionsInto(merged, b, usedSessionIds);

            return merged;
        }

        private static void CopySessionsInto(DAV_ImportedSessionDatabase target, DAV_ImportedSessionDatabase source, HashSet<string> usedSessionIds)
        {
            if (target == null || source == null || source.sessions == null) { return; }

            for (int i = 0; i < source.sessions.Count; i++)
            {
                DAV_ImportedSessionDatabase.ImportedSessionData session = source.sessions[i];
                if (session == null) { continue; }

                // clone the session so the merged database has its own copy of the data
                DAV_ImportedSessionDatabase.ImportedSessionData clonedSession = CloneSession(session);

                // if the session id already exists in the merge, rename it so both can coexist
                clonedSession.sessionId = MakeUniqueSessionId(clonedSession.sessionId, usedSessionIds);

                target.sessions.Add(clonedSession);
            }
        }

        private static DAV_ImportedSessionDatabase.ImportedSessionData CloneSession(DAV_ImportedSessionDatabase.ImportedSessionData source)
        {
            DAV_ImportedSessionDatabase.ImportedSessionData session = new DAV_ImportedSessionDatabase.ImportedSessionData
            {
                sessionId = source.sessionId,
                createdAtUtc = source.createdAtUtc,
                sceneName = source.sceneName
            };

            if (source.loggedEvents != null)
            {
                for (int i = 0; i < source.loggedEvents.Count; i++)
                {
                    DAV_ImportedSessionDatabase.ImportedLoggedEventData srcEvent = source.loggedEvents[i];
                    if (srcEvent == null) { continue; }

                    DAV_ImportedSessionDatabase.ImportedLoggedEventData clonedEvent = new DAV_ImportedSessionDatabase.ImportedLoggedEventData
                    {
                        eventId = srcEvent.eventId,
                        eventDisplayName = srcEvent.eventDisplayName,
                        sessionId = srcEvent.sessionId,
                        timestampUtc = srcEvent.timestampUtc,
                        timeSinceSessionStart = srcEvent.timeSinceSessionStart,
                        sceneName = srcEvent.sceneName,
                        hasPosition = srcEvent.hasPosition,
                        worldPosition = srcEvent.worldPosition,
                        objectName = srcEvent.objectName
                    };

                    if (srcEvent.variables != null)
                    {
                        for (int v = 0; v < srcEvent.variables.Count; v++)
                        {
                            DAV_ImportedSessionDatabase.ImportedEventVar srcVar = srcEvent.variables[v];
                            if (srcVar == null) { continue; }

                            DAV_ImportedSessionDatabase.ImportedEventVar clonedVar = new DAV_ImportedSessionDatabase.ImportedEventVar
                            {
                                variableName = srcVar.variableName,
                                variableType = srcVar.variableType,
                                stringValue = srcVar.stringValue,
                                intValue = srcVar.intValue,
                                floatValue = srcVar.floatValue,
                                boolValue = srcVar.boolValue,
                                vector2Value = srcVar.vector2Value,
                                vector3Value = srcVar.vector3Value
                            };

                            clonedEvent.variables.Add(clonedVar);
                        }
                    }

                    session.loggedEvents.Add(clonedEvent);
                }
            }

            return session;
        }

        private static string MakeUniqueSessionId(string baseSessionId, HashSet<string> usedSessionIds)
        {
            string safeBase = string.IsNullOrWhiteSpace(baseSessionId) ? "MergedSession" : baseSessionId;
            string candidate = safeBase;
            int suffix = 2;

            // keep appending a suffix until the id is unique inside the merged result
            while (usedSessionIds.Contains(candidate))
            {
                candidate = $"{safeBase}_Merged{suffix}";
                suffix++;
            }

            usedSessionIds.Add(candidate);
            return candidate;
        }

        private static string BuildMergedSourcePath(string a, string b)
        {
            if (string.IsNullOrWhiteSpace(a)) { return b ?? string.Empty; }
            if (string.IsNullOrWhiteSpace(b)) { return a; }
            return $"{a}; {b}";
        }
    }
}